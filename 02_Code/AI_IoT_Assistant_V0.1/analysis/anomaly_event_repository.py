"""CSV persistence for anomaly events with single-host concurrency control."""

import csv
import errno
import os
import re
import tempfile
import threading
import time
import uuid
from contextlib import contextmanager
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone

from analysis.anomaly_event_model import AnomalyEvent


DATA_DIR = "data"
EVENT_FILE = os.path.join(DATA_DIR, "anomaly_events.csv")
LOCK_TIMEOUT_SECONDS = 10.0
LOCK_RETRY_SECONDS = 0.05
MAX_DIAGNOSIS_ATTEMPTS = 3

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
    reason: str = ""

    @property
    def updated(self):
        return self.status == "updated"


@dataclass(frozen=True)
class ClaimResult:
    status: str
    event: AnomalyEvent | None
    expected_revision: int
    current_revision: int | None
    claim_token: int | None = None
    reason: str = ""

    @property
    def claimed(self):
        return self.status == "claimed"


@dataclass(frozen=True)
class LeaseResult:
    status: str
    event: AnomalyEvent | None
    expected_revision: int
    current_revision: int | None
    reason: str = ""

    @property
    def renewed(self):
        return self.status == "renewed"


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


def _validate_expected_revision(expected_revision):
    if (
        isinstance(expected_revision, bool)
        or not isinstance(expected_revision, int)
        or expected_revision < 1
    ):
        raise ValueError("expected_revision must be a positive integer.")


def _validate_request_id(request_id):
    if not isinstance(request_id, str):
        raise ValueError("request_id must be a canonical lowercase UUID4 string.")
    try:
        parsed = uuid.UUID(request_id)
    except (ValueError, AttributeError) as exc:
        raise ValueError("request_id must be a canonical lowercase UUID4 string.") from exc
    if str(parsed) != request_id or parsed.version != 4:
        raise ValueError("request_id must be a canonical lowercase UUID4 string.")


def _validate_worker_id(worker_id):
    if not isinstance(worker_id, str) or not worker_id.strip() or worker_id != worker_id.strip():
        raise ValueError("worker_id must be a non-empty string without surrounding spaces.")


def _utc_datetime(value, name):
    if not isinstance(value, datetime):
        raise ValueError(f"{name} must be a timezone-aware UTC datetime.")
    if value.tzinfo is None or value.utcoffset() != timedelta(0):
        raise ValueError(f"{name} must be a timezone-aware UTC datetime.")
    return value.astimezone(timezone.utc)


def _locked_utc_now(now):
    """Resolve the CAS time only after the repository sidecar lock is held.

    A fixed aware datetime remains supported for Phase 1 compatibility and
    deterministic unit tests. Production callers pass a zero-argument
    provider, which is invoked inside the critical section.
    """
    value = now() if callable(now) else now
    return _utc_datetime(value, "now")


def _stored_utc_datetime(value, name="diagnosis_lease_until"):
    if isinstance(value, datetime):
        return _utc_datetime(value, name)
    if not isinstance(value, str) or not value:
        return None
    try:
        parsed = datetime.fromisoformat(value.replace("Z", "+00:00"))
    except ValueError as exc:
        raise RepositorySchemaError(f"Invalid {name} timestamp in Event CSV.") from exc
    try:
        return _utc_datetime(parsed, name)
    except ValueError as exc:
        raise RepositorySchemaError(f"Invalid {name} timestamp in Event CSV.") from exc


def _utc_text(value):
    return _utc_datetime(value, "timestamp").isoformat()


def _validate_report_reference(request_id, report_ref):
    prefix = f"reports/diagnosis/{request_id}/"
    if not isinstance(report_ref, str) or not report_ref.startswith(prefix):
        raise ValueError("report must be a canonical request-scoped report reference.")
    digest = report_ref[len(prefix):]
    if not re.fullmatch(r"[0-9a-f]{64}\.md", digest):
        raise ValueError("report must contain a lowercase SHA-256 content address.")


def _validate_running_claim(current, request_id, claim_token, worker_id):
    if current.process_status == "Closed":
        return "closed", "Event is Closed."
    if current.diagnosis_status != "Running":
        return "not_running", "Diagnosis is not Running."
    if current.diagnosis_request_id != request_id:
        return "stale_claim", "request_id does not match the current diagnosis claim."
    if current.diagnosis_claim_token != claim_token:
        return "stale_claim", "claim_token does not match the current diagnosis claim."
    if current.diagnosis_worker_id != worker_id:
        return "stale_claim", "worker_id does not match the current diagnosis claim."
    return "ok", ""


def _write_replacement_unlocked(events, index, event):
    updated = dict_to_anomaly_event(event.to_dict())
    events[index] = updated
    _atomic_write_rows([item.to_dict() for item in events])
    return updated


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
    _validate_expected_revision(expected_revision)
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
        if current.process_status == "Closed":
            return UpdateResult("closed", current, expected_revision, current.revision,
                                "Closed Events cannot be modified.")
        if updated.process_status == "Closed" and current.diagnosis_status == "Running":
            return UpdateResult("diagnosis_running", current, expected_revision,
                                current.revision, "An active diagnosis prevents Event closure.")
        updated.revision = current.revision + 1
        events[indexes[0]] = updated
        _atomic_write_rows([item.to_dict() for item in events])
        return UpdateResult("updated", updated, expected_revision, updated.revision)


def claim_diagnosis(
    event_id, *, expected_revision, request_id, worker_id, now, lease_until, retry=False
):
    """Atomically claim a Pending Event or explicitly retried Failed Event."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    _validate_worker_id(worker_id)
    if not isinstance(retry, bool):
        raise ValueError("retry must be a boolean.")
    lease_until = _utc_datetime(lease_until, "lease_until")

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return ClaimResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        if current.process_status == "Closed":
            return ClaimResult("closed", current, expected_revision, current.revision)
        if lease_until <= now:
            return ClaimResult("invalid_lease", current, expected_revision, current.revision,
                               reason="A new claim lease_until must be later than now.")

        # Same-request replay is read-only and cannot revive an expired claim.
        if current.diagnosis_status == "Running":
            stored_lease = _stored_utc_datetime(current.diagnosis_lease_until)
            if stored_lease is None or now >= stored_lease:
                return ClaimResult("lease_expired", current, expected_revision,
                                   current.revision, current.diagnosis_claim_token)
            if current.diagnosis_request_id == request_id:
                if current.diagnosis_worker_id != worker_id:
                    return ClaimResult(
                        "stale_claim", current, expected_revision, current.revision,
                        current.diagnosis_claim_token,
                        "The request is owned by a different worker.",
                    )
                return ClaimResult("already_claimed", current, expected_revision,
                                   current.revision, current.diagnosis_claim_token)
            return ClaimResult("already_running", current, expected_revision,
                               current.revision, current.diagnosis_claim_token)

        if current.revision != expected_revision:
            return ClaimResult("revision_conflict", current, expected_revision,
                               current.revision)
        if current.diagnosis_attempts >= MAX_DIAGNOSIS_ATTEMPTS:
            return ClaimResult("attempt_limit", current, expected_revision,
                               current.revision)
        if current.diagnosis_status == "Failed":
            if not retry:
                return ClaimResult("retry_required", current, expected_revision,
                                   current.revision)
            if current.diagnosis_request_id == request_id:
                return ClaimResult("request_reuse", current, expected_revision,
                                   current.revision,
                                   reason="A retry must use a new request_id.")
        elif current.diagnosis_status != "Pending":
            return ClaimResult("invalid_state", current, expected_revision,
                               current.revision)
        elif retry:
            return ClaimResult("invalid_state", current, expected_revision,
                               current.revision,
                               reason="retry=True is only valid for a Failed Event.")

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_status = "Running"
        updated.diagnosis_attempts = current.diagnosis_attempts + 1
        updated.diagnosis_error = ""
        updated.diagnosis_updated_at = _utc_text(now)
        updated.diagnosis_request_id = request_id
        updated.diagnosis_worker_id = worker_id
        updated.diagnosis_lease_until = _utc_text(lease_until)
        updated.diagnosis_claim_token = current.diagnosis_claim_token + 1
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return ClaimResult("claimed", updated, expected_revision, updated.revision,
                           updated.diagnosis_claim_token)


def renew_diagnosis_lease(
    event_id, *, expected_revision, request_id, claim_token, worker_id, now, lease_until
):
    """Extend the current unexpired claim lease without changing its token."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    _validate_worker_id(worker_id)
    if isinstance(claim_token, bool) or not isinstance(claim_token, int) or claim_token < 1:
        raise ValueError("claim_token must be a positive integer.")
    lease_until = _utc_datetime(lease_until, "lease_until")

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return LeaseResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        claim_status, reason = _validate_running_claim(
            current, request_id, claim_token, worker_id
        )
        if claim_status != "ok":
            return LeaseResult(claim_status, current, expected_revision,
                               current.revision, reason)
        if current.revision != expected_revision:
            return LeaseResult("revision_conflict", current, expected_revision,
                               current.revision)
        old_lease = _stored_utc_datetime(current.diagnosis_lease_until)
        if old_lease is None or now >= old_lease:
            return LeaseResult("lease_expired", current, expected_revision,
                               current.revision)
        if lease_until <= now:
            return LeaseResult("invalid_lease", current, expected_revision,
                               current.revision,
                               "A renewed lease_until must be later than now.")
        if lease_until <= old_lease:
            return LeaseResult("lease_not_extended", current, expected_revision,
                               current.revision, "A renewal must extend the existing lease.")

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_lease_until = _utc_text(lease_until)
        updated.diagnosis_updated_at = _utc_text(now)
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return LeaseResult("renewed", updated, expected_revision, updated.revision)


def recover_expired_diagnosis(
    event_id, *, expected_revision, request_id, claim_token, now, reason
):
    """Mark an expired Running diagnosis as Failed/Interrupted atomically."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    if isinstance(claim_token, bool) or not isinstance(claim_token, int) or claim_token < 1:
        raise ValueError("claim_token must be a positive integer.")
    if not isinstance(reason, str) or not reason.strip():
        raise ValueError("reason must be a non-empty string.")

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return UpdateResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        if current.process_status == "Closed":
            return UpdateResult("closed", current, expected_revision, current.revision)
        claim_status, detail = _validate_running_claim(
            current, request_id, claim_token, current.diagnosis_worker_id
        )
        if claim_status != "ok":
            return UpdateResult(claim_status, current, expected_revision,
                                current.revision, detail)
        if current.revision != expected_revision:
            return UpdateResult("revision_conflict", current, expected_revision,
                                current.revision)
        old_lease = _stored_utc_datetime(current.diagnosis_lease_until)
        if old_lease is None or now < old_lease:
            return UpdateResult("lease_active", current, expected_revision,
                                current.revision)

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_status = "Failed"
        updated.diagnosis_error = reason.strip()
        updated.diagnosis_updated_at = _utc_text(now)
        updated.diagnosis_worker_id = ""
        updated.diagnosis_lease_until = ""
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return UpdateResult("updated", updated, expected_revision, updated.revision)


def adopt_candidate_commit(
    event_id, *, expected_revision, request_id, expired_claim_token,
    recovery_worker_id, now, lease_until
):
    """Fence an expired claim and authorize a recovery worker to commit its candidate."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    _validate_worker_id(recovery_worker_id)
    if (
        isinstance(expired_claim_token, bool)
        or not isinstance(expired_claim_token, int)
        or expired_claim_token < 1
    ):
        raise ValueError("expired_claim_token must be a positive integer.")
    lease_until = _utc_datetime(lease_until, "lease_until")

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return ClaimResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        if current.process_status == "Closed":
            return ClaimResult("closed", current, expected_revision, current.revision,
                               current.diagnosis_claim_token)
        if current.revision != expected_revision:
            return ClaimResult("revision_conflict", current, expected_revision,
                               current.revision, current.diagnosis_claim_token)
        claim_status, reason = _validate_running_claim(
            current, request_id, expired_claim_token, current.diagnosis_worker_id
        )
        if claim_status != "ok":
            return ClaimResult(claim_status, current, expected_revision,
                               current.revision, current.diagnosis_claim_token, reason)
        old_lease = _stored_utc_datetime(current.diagnosis_lease_until)
        if old_lease is None or now < old_lease:
            return ClaimResult("lease_active", current, expected_revision,
                               current.revision, current.diagnosis_claim_token)
        if lease_until <= now:
            return ClaimResult("invalid_lease", current, expected_revision,
                               current.revision, current.diagnosis_claim_token,
                               "A recovery lease_until must be later than now.")

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_worker_id = recovery_worker_id
        updated.diagnosis_lease_until = _utc_text(lease_until)
        updated.diagnosis_updated_at = _utc_text(now)
        updated.diagnosis_claim_token = current.diagnosis_claim_token + 1
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return ClaimResult("adopted", updated, expected_revision, updated.revision,
                           updated.diagnosis_claim_token)


def commit_diagnosis(
    event_id, *, expected_revision, request_id, claim_token, worker_id, now, result_fields
):
    """Commit a validated candidate projection under the current live fencing claim."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    _validate_worker_id(worker_id)
    if isinstance(claim_token, bool) or not isinstance(claim_token, int) or claim_token < 1:
        raise ValueError("claim_token must be a positive integer.")
    if not isinstance(result_fields, dict):
        raise TypeError("result_fields must be a dictionary.")
    if set(result_fields) != {"report"}:
        raise ValueError("result_fields must contain only the validated report reference.")
    report = result_fields["report"]
    if not isinstance(report, str) or not report.strip():
        raise ValueError("The report reference must be a non-empty string.")
    _validate_report_reference(request_id, report)

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return UpdateResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        claim_status, reason = _validate_running_claim(
            current, request_id, claim_token, worker_id
        )
        if claim_status != "ok":
            return UpdateResult(claim_status, current, expected_revision,
                                current.revision, reason)
        if current.revision != expected_revision:
            return UpdateResult("revision_conflict", current, expected_revision,
                                current.revision)
        lease_until = _stored_utc_datetime(current.diagnosis_lease_until)
        if lease_until is None or now >= lease_until:
            return UpdateResult("lease_expired", current, expected_revision,
                                current.revision)

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_status = "Success"
        updated.report = report
        updated.diagnosis_error = ""
        updated.diagnosis_updated_at = _utc_text(now)
        updated.diagnosis_lease_until = ""
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return UpdateResult("updated", updated, expected_revision, updated.revision)


def fail_diagnosis(
    event_id, *, expected_revision, request_id, claim_token, worker_id, now,
    error_code, error_message
):
    """Persist a fenced Worker failure while its claim lease is still valid."""
    _validate_event_id(event_id)
    _validate_expected_revision(expected_revision)
    _validate_request_id(request_id)
    _validate_worker_id(worker_id)
    if isinstance(claim_token, bool) or not isinstance(claim_token, int) or claim_token < 1:
        raise ValueError("claim_token must be a positive integer.")
    if not isinstance(error_code, str) or not error_code.strip():
        raise ValueError("error_code must be a non-empty string.")
    if not isinstance(error_message, str) or not error_message.strip():
        raise ValueError("error_message must be a non-empty string.")

    with _repository_lock():
        now = _locked_utc_now(now)
        events = _load_events_unlocked()
        indexes = [i for i, item in enumerate(events) if item.event_id == event_id]
        if not indexes:
            return UpdateResult("not_found", None, expected_revision, None)
        if len(indexes) != 1:
            raise ValueError(f"Duplicate anomaly event ID found: {event_id}")
        current = events[indexes[0]]
        claim_status, reason = _validate_running_claim(
            current, request_id, claim_token, worker_id
        )
        if claim_status != "ok":
            return UpdateResult(claim_status, current, expected_revision,
                                current.revision, reason)
        if current.revision != expected_revision:
            return UpdateResult("revision_conflict", current, expected_revision,
                                current.revision)
        lease_until = _stored_utc_datetime(current.diagnosis_lease_until)
        if lease_until is None or now >= lease_until:
            return UpdateResult("lease_expired", current, expected_revision,
                                current.revision)

        updated = dict_to_anomaly_event(current.to_dict())
        updated.diagnosis_status = "Failed"
        updated.diagnosis_error = f"{error_code.strip()}: {error_message.strip()}"
        updated.diagnosis_updated_at = _utc_text(now)
        updated.diagnosis_worker_id = ""
        updated.diagnosis_lease_until = ""
        updated.revision = current.revision + 1
        updated = _write_replacement_unlocked(events, indexes[0], updated)
        return UpdateResult("updated", updated, expected_revision, updated.revision)


def update_anomaly_event(event):
    """Backward-compatible bool API; event.revision is the expected version."""
    result = update_event(event, expected_revision=event.revision)
    if result.updated:
        event.revision = result.current_revision
        return True
    return False
