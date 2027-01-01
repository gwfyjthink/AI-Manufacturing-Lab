
import json
import hashlib
import os
import tempfile
import threading
import time
from contextlib import contextmanager

from analysis.diagnosis_model import DiagnosisResult


DATA_DIR = "data"

DIAGNOSIS_FILE = os.path.join(
    DATA_DIR,
    "diagnosis_results.json"
)

_task_projection_thread_lock = threading.RLock()


@contextmanager
def _task_projection_lock(timeout_seconds=10.0):
    """Serialize task projection read/modify/atomic-write across processes."""
    os.makedirs(DATA_DIR, exist_ok=True)
    lock_path = DIAGNOSIS_FILE + ".lock"
    with _task_projection_thread_lock:
        stream = open(lock_path, "a+b")
        try:
            stream.seek(0, os.SEEK_END)
            if stream.tell() == 0:
                stream.write(b"0")
                stream.flush()
            deadline = time.monotonic() + timeout_seconds
            while True:
                try:
                    stream.seek(0)
                    if os.name == "nt":
                        import msvcrt
                        msvcrt.locking(stream.fileno(), msvcrt.LK_NBLCK, 1)
                    else:
                        import fcntl
                        fcntl.flock(stream.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
                    break
                except (OSError, BlockingIOError):
                    if time.monotonic() >= deadline:
                        raise TimeoutError("Timed out waiting for diagnosis projection lock.")
                    time.sleep(0.02)
            try:
                yield
            finally:
                stream.seek(0)
                if os.name == "nt":
                    import msvcrt
                    msvcrt.locking(stream.fileno(), msvcrt.LK_UNLCK, 1)
                else:
                    import fcntl
                    fcntl.flock(stream.fileno(), fcntl.LOCK_UN)
        finally:
            stream.close()


# ========================================================
# Atomic JSON Write
# ========================================================

def _atomic_write_json(data):
    """
    安全写入 JSON：

    1. 先写入同目录临时文件
    2. 完整写入后 flush 和 fsync
    3. 使用 os.replace 替换原文件
    4. 失败时保留原文件
    """

    os.makedirs(DATA_DIR, exist_ok=True)

    temp_path = None

    try:

        with tempfile.NamedTemporaryFile(
            mode="w",
            encoding="utf-8",
            dir=DATA_DIR,
            prefix="diagnosis_results_",
            suffix=".tmp",
            delete=False
        ) as file:

            temp_path = file.name

            json.dump(
                data,
                file,
                ensure_ascii=False,
                indent=4
            )

            file.flush()
            os.fsync(file.fileno())

        os.replace(
            temp_path,
            DIAGNOSIS_FILE
        )

        return True

    except Exception:

        if temp_path and os.path.exists(temp_path):

            try:
                os.remove(temp_path)

            except OSError:
                pass

        raise


# ========================================================
# Initialize Diagnosis File
# ========================================================

def initialize_diagnosis_file():
    """
    初始化 AI Diagnosis JSON 文件。
    """

    os.makedirs(
        DATA_DIR,
        exist_ok=True
    )

    if not os.path.exists(DIAGNOSIS_FILE):

        _atomic_write_json({})


# ========================================================
# Load Diagnosis Results
# ========================================================

def load_diagnosis_results():
    """
    读取全部 AI Diagnosis。

    注意：
    JSON 损坏时抛出异常，不允许将损坏文件
    当成空数据库继续覆盖。
    """

    initialize_diagnosis_file()

    try:

        with open(
            DIAGNOSIS_FILE,
            "r",
            encoding="utf-8"
        ) as file:

            data = json.load(file)

    except json.JSONDecodeError as e:

        raise ValueError(
            "Diagnosis JSON file is corrupted. "
            "Write operation stopped to protect existing data."
        ) from e

    if not isinstance(data, dict):

        raise ValueError(
            "Invalid Diagnosis JSON structure. "
            "Expected a dictionary."
        )

    return data


# ========================================================
# Save Diagnosis
# ========================================================

def _save_diagnosis_unlocked(event_id, diagnosis):
    """
    保存指定 Event ID 的结构化 AI Diagnosis。

    支持：
    1. DiagnosisResult
    2. dict

    同一个 Event ID 再次保存时，
    会覆盖该事件之前的诊断结果。
    """

    if not event_id:

        raise ValueError(
            "event_id cannot be empty."
        )

    results = load_diagnosis_results()

    # DiagnosisResult -> Dictionary
    if isinstance(diagnosis, DiagnosisResult):

        diagnosis = diagnosis.to_dict()

    elif isinstance(diagnosis, dict):

        diagnosis = dict(diagnosis)

    else:

        raise TypeError(
            "diagnosis must be DiagnosisResult or dict."
        )

    # 保存前验证 JSON 可序列化
    try:

        json.dumps(
            diagnosis,
            ensure_ascii=False
        )

    except (TypeError, ValueError) as e:

        raise ValueError(
            "Diagnosis contains non-JSON-serializable data."
        ) from e

    # 同一 Event ID 覆盖旧结果
    results[event_id] = diagnosis

    _atomic_write_json(results)

    return True


def save_diagnosis(event_id, diagnosis):
    """Backward-compatible event-keyed save under the shared JSON sidecar lock."""
    with _task_projection_lock():
        return _save_diagnosis_unlocked(event_id, diagnosis)


def _publish_task_diagnosis_unlocked(event_id, request_id, candidate_sha256, diagnosis):
    """Idempotently publish a Task Service candidate after CSV Success.

    Legacy event-keyed entries remain plain DiagnosisResult dictionaries for
    existing readers.  A reserved metadata index records request/hash identity
    so retries can prove that a prior publication is the same projection.
    """
    if not all(isinstance(value, str) and value for value in (event_id, request_id)):
        raise ValueError("event_id and request_id must be non-empty strings.")
    if (not isinstance(candidate_sha256, str) or len(candidate_sha256) != 64
            or any(ch not in "0123456789abcdef" for ch in candidate_sha256)):
        raise ValueError("candidate_sha256 must be a lowercase SHA-256 digest.")
    if isinstance(diagnosis, DiagnosisResult):
        diagnosis_data = diagnosis.to_dict()
    elif isinstance(diagnosis, dict):
        diagnosis_data = dict(diagnosis)
    else:
        raise TypeError("diagnosis must be DiagnosisResult or dict.")
    diagnosis_data["event_id"] = event_id
    encoded = json.dumps(diagnosis_data, ensure_ascii=False, sort_keys=True, separators=(",", ":"))
    payload_hash = hashlib.sha256(encoded.encode("utf-8")).hexdigest()
    results = load_diagnosis_results()
    current = results.get(event_id, {})
    if not isinstance(current, dict):
        raise ValueError("Existing event diagnosis is corrupted.")
    index = current.setdefault("_task_projections", {})
    if not isinstance(index, dict):
        raise ValueError("Task projection index is corrupted.")
    prior = index.get(request_id)
    expected = {
        "event_id": event_id,
        "candidate_sha256": candidate_sha256,
        "diagnosis_sha256": payload_hash,
        "diagnosis": json.loads(encoded),
    }
    if prior is not None:
        if prior != expected:
            raise ValueError("request_id was already published with different candidate content.")
        return True
    index[request_id] = expected
    diagnosis_data["_task_projections"] = index
    results[event_id] = diagnosis_data
    _atomic_write_json(results)
    return True


def publish_task_diagnosis(event_id, request_id, candidate_sha256, diagnosis):
    """Cross-process locked wrapper for idempotent task result publication."""
    with _task_projection_lock():
        return _publish_task_diagnosis_unlocked(
            event_id, request_id, candidate_sha256, diagnosis
        )


def find_task_projection(request_id):
    """Return request-aware publication metadata, or None."""
    if not isinstance(request_id, str) or not request_id:
        return None
    results = load_diagnosis_results()
    matches = []
    for value in results.values():
        if not isinstance(value, dict):
            continue
        index = value.get("_task_projections", {})
        if not isinstance(index, dict):
            raise ValueError("Task projection index is corrupted.")
        if isinstance(index.get(request_id), dict):
            matches.append(index[request_id])
    if len(matches) > 1:
        raise ValueError("request_id appears in multiple event projection indexes.")
    return dict(matches[0]) if matches else None


# ========================================================
# Find Diagnosis
# ========================================================

def find_diagnosis(event_id):
    """
    根据 Event ID 查找 AI Diagnosis。

    返回：
    - dict
    - None
    """

    if not event_id:
        return None

    results = load_diagnosis_results()

    return results.get(event_id)


# ========================================================
# Delete Diagnosis
# ========================================================

def _delete_diagnosis_unlocked(event_id):
    """
    删除指定 Event ID 的 Diagnosis。
    """

    if not event_id:
        return False

    results = load_diagnosis_results()

    if event_id not in results:
        return False

    del results[event_id]

    _atomic_write_json(results)

    return True


def delete_diagnosis(event_id):
    """Delete an event diagnosis under the shared JSON sidecar lock."""
    with _task_projection_lock():
        return _delete_diagnosis_unlocked(event_id)
