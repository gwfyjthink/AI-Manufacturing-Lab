"""CSV persistence for anomaly events with single-host concurrency control."""

import csv
import errno
import os
import tempfile
import threading
import time
from contextlib import contextmanager
from dataclasses import dataclass
from datetime import datetime

from analysis.anomaly_event_model import AnomalyEvent


DATA_DIR = "data"
EVENT_FILE = os.path.join(DATA_DIR, "anomaly_events.csv")
LOCK_TIMEOUT_SECONDS = 10.0
LOCK_RETRY_SECONDS = 0.05

BASE_FIELDNAMES = [
    "event_id", "device_id", "start_time", "end_time",
    "duration_seconds", "status", "temperature", "pressure",
    "risk_level", "report", "process_status", "processing_start_time",
    "handling_record", "close_reason", "closed_time", "diagnosis_status",
    "diagnosis_attempts", "diagnosis_error", "diagnosis_updated_at",
]
FIELDNAMES = BASE_FIELDNAMES + [
    "revision", "diagnosis_request_id", "diagnosis_worker_id",
    "diagnosis_lease_until", "diagnosis_claim_token",
]
LEGACY_15_FIELDNAMES = BASE_FIELDNAMES[:15]
LEGACY_19_FIELDNAMES = BASE_FIELDNAMES


class RepositoryError(RuntimeError):
    """Base class for repository infrastructure errors."""


class RepositoryLockTimeout(RepositoryError):
    """Raised when the sidecar lock cannot be acquired in time."""


class RepositoryWriteError(RepositoryError, OSError):
    """Raised when an atomic CSV write fails."""


class RepositorySchemaError(RepositoryError, ValueError):
    """Raised when a CSV schema is not one of the supported versions."""


@dataclass(frozen=True)
class UpdateResult:
    status: str
    event: AnomalyEvent | None
    expected_revision: int
    current_revision: int | None

    @property
    def updated(self):
        return self.status == "updated"


_registry_guard = threading.Lock()
_thread_locks = {}


def _thread_lock_for(path):
    key = os.path.abspath(path).casefold()
    with _registry_guard:
        return _thread_locks.setdefault(key, threading.RLock())


@contextmanager
def _repository_lock():
    """Lock the complete repository transaction using a stable sidecar file."""
    lock_path = EVENT_FILE + ".lock"
    os.makedirs(os.path.dirname(EVENT_FILE) or ".", exist_ok=True)
    thread_lock = _thread_lock_for(lock_path)
    if not thread_lock.acquire(timeout=LOCK_TIMEOUT_SECONDS):
        raise RepositoryLockTimeout(f"Timed out waiting for repository lock: {lock_path}")
    lock_file = None
    try:
        lock_file = open(lock_path, "a+b")
        lock_file.seek(0, os.SEEK_END)
        if lock_file.tell() == 0:
            lock_file.write(b"0")
            lock_file.flush()
        deadline = time.monotonic() + LOCK_TIMEOUT_SECONDS
        while True:
            try:
                lock_file.seek(0)
                if os.name == "nt":
                    import msvcrt
                    msvcrt.locking(lock_file.fileno(), msvcrt.LK_NBLCK, 1)
                else:
                    import fcntl
                    fcntl.flock(lock_file.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
                break
            except (OSError, BlockingIOError) as exc:
                if time.monotonic() >= deadline:
                    raise RepositoryLockTimeout(
                        f"Timed out waiting for repository lock: {lock_path}"
                    ) from exc
                time.sleep(LOCK_RETRY_SECONDS)
        try:
            yield
        finally:
            lock_file.seek(0)
            if os.name == "nt":
                import msvcrt
                msvcrt.locking(lock_file.fileno(), msvcrt.LK_UNLCK, 1)
            else:
                import fcntl
                fcntl.flock(lock_file.fileno(), fcntl.LOCK_UN)
    finally:
        if lock_file is not None:
            lock_file.close()
        thread_lock.release()


def _atomic_write_rows(rows):
    directory = os.path.dirname(EVENT_FILE) or "."
    os.makedirs(directory, exist_ok=True)
    temp_path = None
    try:
        with tempfile.NamedTemporaryFile(
            mode="w", newline="", encoding="utf-8-sig", dir=directory,
            prefix="anomaly_events_", suffix=".tmp", delete=False
        ) as file:
            temp_path = file.name
            writer = csv.DictWriter(file, fieldnames=FIELDNAMES)
            writer.writeheader()
            writer.writerows(rows)
            file.flush()
            os.fsync(file.fileno())
        os.replace(temp_path, EVENT_FILE)
    except Exception as exc:
        if temp_path and os.path.exists(temp_path):
            try:
                os.remove(temp_path)
            except OSError:
                pass
        raise RepositoryWriteError(f"Failed to atomically write anomaly events: {exc}") from exc


def _default_new_fields(row):
    row.setdefault("diagnosis_status", "Pending")
    row.setdefault("diagnosis_attempts", "0")
    row.setdefault("diagnosis_error", "")
    row.setdefault("diagnosis_updated_at", "")
    row["revision"] = row.get("revision") or "1"
    row["diagnosis_request_id"] = row.get("diagnosis_request_id") or ""
    row["diagnosis_worker_id"] = row.get("diagnosis_worker_id") or ""
    row["diagnosis_lease_until"] = row.get("diagnosis_lease_until") or ""
    row["diagnosis_claim_token"] = row.get("diagnosis_claim_token") or "0"
    return row


def _initialize_event_file_unlocked():
    os.makedirs(DATA_DIR, exist_ok=True)
    if not os.path.exists(EVENT_FILE):
        _atomic_write_rows([])
        return
    with open(EVENT_FILE, "r", newline="", encoding="utf-8-sig") as file:
        reader = csv.DictReader(file)
        fields = reader.fieldnames
        rows = list(reader)
    if fields == FIELDNAMES:
        return
    if fields not in (LEGACY_15_FIELDNAMES, LEGACY_19_FIELDNAMES):
        raise RepositorySchemaError(
            f"Unexpected CSV schema version. Current fields: {fields}. Manual migration required."
        )
    migrated = [_default_new_fields(dict(row)) for row in rows]
    _atomic_write_rows(migrated)
    print(f"Anomaly Event CSV migrated: {len(fields)} -> {len(FIELDNAMES)} columns")


def initialize_event_file():
    with _repository_lock():
        _initialize_event_file_unlocked()


def dict_to_anomaly_event(data):
    return AnomalyEvent(
        event_id=data["event_id"], device_id=data["device_id"],
        start_time=data["start_time"], temperature=float(data["temperature"]),
        pressure=float(data["pressure"]), status=data["status"],
        risk_level=data.get("risk_level") or "Medium", report=data.get("report") or "",
        end_time=(
            data["end_time"] if isinstance(data.get("end_time"), datetime)
            else datetime.fromisoformat(data["end_time"])
            if data.get("end_time") else None
        ),
        duration_seconds=int(data.get("duration_seconds") or 0),
        process_status=data.get("process_status") or "Open",
        handling_record=data.get("handling_record") or "", close_reason=data.get("close_reason") or "",
        closed_time=data.get("closed_time") or None,
        processing_start_time=data.get("processing_start_time") or None,
        diagnosis_status=data.get("diagnosis_status") or "Pending",
        diagnosis_attempts=int(data.get("diagnosis_attempts") or 0),
        diagnosis_error=data.get("diagnosis_error") or "",
        diagnosis_updated_at=data.get("diagnosis_updated_at") or None,
        revision=int(data.get("revision") or 1),
        diagnosis_request_id=data.get("diagnosis_request_id") or "",
        diagnosis_worker_id=data.get("diagnosis_worker_id") or "",
        diagnosis_lease_until=data.get("diagnosis_lease_until") or "",
        diagnosis_claim_token=int(data.get("diagnosis_claim_token") or 0),
    )


def _validate_event_id(event_id):
    if not isinstance(event_id, str):
        raise ValueError("Event ID must be a string.")
    if not event_id.strip():
        raise ValueError("Event ID cannot be empty.")
    if event_id != event_id.strip():
        raise ValueError(f"Event ID contains leading or trailing spaces: {event_id!r}")
    return True


def _load_events_unlocked():
    _initialize_event_file_unlocked()
    with open(EVENT_FILE, "r", newline="", encoding="utf-8-sig") as file:
        rows = list(csv.DictReader(file))
    events, seen = [], set()
    for row in rows:
        event_id = row.get("event_id")
        _validate_event_id(event_id)
        if event_id in seen:
            raise ValueError(f"Duplicate anomaly event ID found in CSV: {event_id}")
        seen.add(event_id)
        events.append(dict_to_anomaly_event(row))
    return events


def load_anomaly_events():
    with _repository_lock():
        return _load_events_unlocked()


def find_anomaly_event(event_id):
    _validate_event_id(event_id)
    with _repository_lock():
        return next((event for event in _load_events_unlocked() if event.event_id == event_id), None)


def save_anomaly_event(event):
    if not isinstance(event, AnomalyEvent):
        raise TypeError("event must be an AnomalyEvent object.")
    _validate_event_id(event.event_id)
    with _repository_lock():
        events = _load_events_unlocked()
        if any(existing.event_id == event.event_id for existing in events):
            raise ValueError(f"Duplicate anomaly event ID: {event.event_id}")
        event.revision = 1
        event.diagnosis_request_id = ""
        event.diagnosis_worker_id = ""
        event.diagnosis_lease_until = ""
        event.diagnosis_claim_token = 0
        rows = [item.to_dict() for item in events] + [event.to_dict()]
        _atomic_write_rows(rows)
    return True


def update_event(event, *, expected_revision):
    if not isinstance(event, AnomalyEvent):
        raise TypeError("event must be an AnomalyEvent object.")
    _validate_event_id(event.event_id)
    if isinstance(expected_revision, bool) or not isinstance(expected_revision, int) or expected_revision < 1:
        raise ValueError("expected_revision must be a positive integer.")
    if event.revision != expected_revision:
        raise ValueError("event.revision must match expected_revision.")
    with _repository_lock():
        events = _load_events_unlocked()
        indexes = [i for i, current in enumerate(events) if current.event_id == event.event_id]
        if not indexes:
            return UpdateResult("not_found", None, expected_revision, None)
        if len(indexes) > 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event.event_id}")
        current = events[indexes[0]]
        if current.revision != expected_revision:
            return UpdateResult("revision_conflict", current, expected_revision, current.revision)
        updated = dict_to_anomaly_event(event.to_dict())
        updated.revision = current.revision + 1
        events[indexes[0]] = updated
        _atomic_write_rows([item.to_dict() for item in events])
        return UpdateResult("updated", updated, expected_revision, updated.revision)


def update_anomaly_event(event):
    """Backward-compatible bool API; event.revision is the expected version."""
    result = update_event(event, expected_revision=event.revision)
    if result.updated:
        event.revision = result.current_revision
        return True
    return False
