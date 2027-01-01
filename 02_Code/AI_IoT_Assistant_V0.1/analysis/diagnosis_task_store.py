"""Durable, append-only journal for diagnosis task lifecycle events.

This module deliberately does not import or call the Event Repository, Agent,
RAG, Dashboard, or Collector. A caller must provide an explicit journal path.
"""

import hashlib
import json
import os
import threading
import time
import uuid
from contextlib import contextmanager
from dataclasses import dataclass
from datetime import datetime, timezone


DEFAULT_LOCK_TIMEOUT_SECONDS = 10.0
LOCK_RETRY_SECONDS = 0.05

JOURNAL_EVENT_TYPES = frozenset({
    "Accepted",
    "ClaimIntent",
    "Claimed",
    "RenewIntent",
    "Renewed",
    "CandidateReady",
    "CommitIntent",
    "CommitConfirmed",
    "Committed",  # compatibility spelling used in the CR-10 plan
    "FailureIntent",
    "Failed",
    "RecoveryIntent",
    "Recovered",
    "ClosedConflict",
    "Superseded",
    "ProjectionConfirmed",
})

TASK_STATUS_BY_EVENT = {
    "Accepted": "Accepted",
    "ClaimIntent": "ClaimPending",
    "Claimed": "Running",
    "RenewIntent": "RenewPending",
    "Renewed": "Running",
    "CandidateReady": "CandidateReady",
    "CommitIntent": "CommitPending",
    "CommitConfirmed": "Success",
    "Committed": "Success",
    "FailureIntent": "FailurePending",
    "Failed": "Failed",
    "RecoveryIntent": "RecoveryPending",
    # A successful candidate adoption acknowledges a fresh Running claim.
    "Recovered": "Running",
    "ClosedConflict": "ClosedConflict",
    "Superseded": "Superseded",
    "ProjectionConfirmed": "ProjectionConfirmed",
}

_ALLOWED_TRANSITIONS = {
    "Accepted": frozenset({"ClaimIntent"}),
    "ClaimPending": frozenset({"Claimed", "ClosedConflict", "Superseded"}),
    "Running": frozenset({"RenewIntent", "CandidateReady", "RecoveryIntent", "FailureIntent", "ClosedConflict", "Superseded"}),
    "RenewPending": frozenset({"Renewed", "ClosedConflict", "Superseded"}),
    "CandidateReady": frozenset({"CommitIntent", "RecoveryIntent", "FailureIntent", "ClosedConflict", "Superseded"}),
    # Candidate-integrity failure is the one conditional FailureIntent allowed
    # after CommitIntent. Its payload is checked in _validate_event_transition.
    "CommitPending": frozenset({"CommitConfirmed", "RecoveryIntent", "FailureIntent", "ClosedConflict", "Superseded"}),
    "FailurePending": frozenset({"RecoveryIntent", "Failed", "ClosedConflict", "Superseded"}),
    "RecoveryPending": frozenset({"RecoveryIntent", "Failed", "Recovered", "ClosedConflict", "Superseded"}),
    "Recovered": frozenset({"CommitIntent", "RenewIntent", "FailureIntent"}),
    "Success": frozenset({"ProjectionConfirmed"}),
}

ACK_SOURCE_TYPES = {
    "Claimed": frozenset({"ClaimIntent"}),
    "Renewed": frozenset({"RenewIntent"}),
    "Recovered": frozenset({"RecoveryIntent"}),
    "CommitConfirmed": frozenset({"CommitIntent"}),
    "Committed": frozenset({"CommitIntent"}),  # read-only legacy replay
    "ProjectionConfirmed": frozenset({"CommitConfirmed"}),
}
PENDING_INTENT_TYPES = frozenset({
    "ClaimIntent", "RenewIntent", "CandidateReady", "CommitIntent",
    "FailureIntent", "RecoveryIntent", "Claimed", "Renewed", "Recovered",
})


class TaskJournalError(RuntimeError):
    """Base class for Task Journal errors."""


class IdempotencyKeyConflict(TaskJournalError):
    """A request ID was already bound to a different Event ID."""


class JournalTransitionConflict(TaskJournalError):
    """A transition ID was replayed with different transition contents."""


class JournalCorruptionError(TaskJournalError):
    """A complete Journal record failed parsing, schema, chain, or hash checks."""


class JournalWriteError(TaskJournalError):
    """A Journal append or durability sync failed."""


class JournalRepairError(TaskJournalError):
    """An incomplete tail could not be safely quarantined and repaired."""


class JournalLockTimeout(TaskJournalError):
    """The cross-process Journal sidecar lock timed out."""


@dataclass(frozen=True)
class JournalRecord:
    sequence: int
    transition_id: str
    request_id: str
    event_id: str
    event_type: str
    timestamp_utc: str
    payload: dict
    previous_hash: str
    record_hash: str


@dataclass(frozen=True)
class TaskSnapshot:
    request_id: str
    event_id: str
    status: str
    latest_event_type: str
    latest_sequence: int
    claim_token: int | None
    worker_id: str | None
    lease_until: str | None
    revision: int | None
    attempts: int | None
    error: str | None
    payload: dict


@dataclass(frozen=True)
class JournalAppendResult:
    record: JournalRecord
    task: TaskSnapshot
    duplicate: bool


@dataclass(frozen=True)
class JournalReplayResult:
    records: tuple
    tasks: dict
    repaired_partial_tail: bool = False
    discarded_partial_bytes: int = 0
    quarantine_path: str | None = None


_registry_guard = threading.Lock()
_thread_locks = {}


def _thread_lock_for(path):
    key = os.path.abspath(path).casefold()
    with _registry_guard:
        return _thread_locks.setdefault(key, threading.RLock())


def _utc_now():
    return datetime.now(timezone.utc).isoformat(timespec="microseconds").replace("+00:00", "Z")


def _canonical_json(value):
    return json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":"))


def _record_hash(record_without_hash):
    return hashlib.sha256(_canonical_json(record_without_hash).encode("utf-8")).hexdigest()


class TaskJournal:
    """Append-only JSONL task journal with request and transition idempotency."""

    def __init__(self, journal_path, lock_timeout_seconds=DEFAULT_LOCK_TIMEOUT_SECONDS):
        if not isinstance(journal_path, (str, os.PathLike)):
            raise TypeError("journal_path must be a string or path-like value.")
        self.path = os.path.abspath(os.fspath(journal_path))
        self.lock_path = self.path + ".lock"
        self.lock_timeout_seconds = float(lock_timeout_seconds)
        if self.lock_timeout_seconds <= 0:
            raise ValueError("lock_timeout_seconds must be positive.")

    @contextmanager
    def _locked(self):
        os.makedirs(os.path.dirname(self.path) or ".", exist_ok=True)
        thread_lock = _thread_lock_for(self.lock_path)
        if not thread_lock.acquire(timeout=self.lock_timeout_seconds):
            raise JournalLockTimeout(f"Timed out waiting for Task Journal lock: {self.lock_path}")
        lock_file = None
        acquired_os_lock = False
        try:
            lock_file = open(self.lock_path, "a+b")
            lock_file.seek(0, os.SEEK_END)
            if lock_file.tell() == 0:
                lock_file.write(b"0")
                lock_file.flush()
            deadline = time.monotonic() + self.lock_timeout_seconds
            while True:
                try:
                    lock_file.seek(0)
                    if os.name == "nt":
                        import msvcrt
                        msvcrt.locking(lock_file.fileno(), msvcrt.LK_NBLCK, 1)
                    else:
                        import fcntl
                        fcntl.flock(lock_file.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
                    acquired_os_lock = True
                    break
                except (OSError, BlockingIOError) as exc:
                    if time.monotonic() >= deadline:
                        raise JournalLockTimeout(
                            f"Timed out waiting for Task Journal lock: {self.lock_path}"
                        ) from exc
                    time.sleep(LOCK_RETRY_SECONDS)
            yield
        finally:
            if lock_file is not None:
                if acquired_os_lock:
                    try:
                        lock_file.seek(0)
                        if os.name == "nt":
                            import msvcrt
                            msvcrt.locking(lock_file.fileno(), msvcrt.LK_UNLCK, 1)
                        else:
                            import fcntl
                            fcntl.flock(lock_file.fileno(), fcntl.LOCK_UN)
                    finally:
                        lock_file.close()
                else:
                    lock_file.close()
            thread_lock.release()

    @staticmethod
    def _validate_identity(request_id, event_id):
        if not isinstance(request_id, str) or not request_id.strip():
            raise ValueError("request_id must be a non-empty UUID4 string.")
        try:
            parsed = uuid.UUID(request_id)
        except (ValueError, AttributeError) as exc:
            raise ValueError("request_id must be a valid UUID4 string.") from exc
        if str(parsed) != request_id:
            raise ValueError("request_id must use canonical lowercase hyphenated UUID format.")
        if parsed.version != 4:
            raise ValueError("request_id must use UUID version 4.")
        if not isinstance(event_id, str) or not event_id.strip():
            raise ValueError("event_id must be a non-empty string.")
        if event_id != event_id.strip():
            raise ValueError("event_id cannot contain leading or trailing spaces.")

    @staticmethod
    def _validate_transition_id(transition_id):
        if not isinstance(transition_id, str) or not transition_id.strip():
            raise ValueError("transition_id must be a canonical UUID string.")
        try:
            parsed = uuid.UUID(transition_id)
        except (ValueError, AttributeError) as exc:
            raise ValueError("transition_id must be a valid UUID string.") from exc
        if str(parsed) != transition_id:
            raise ValueError("transition_id must use canonical lowercase hyphenated UUID format.")

    @staticmethod
    def _semantic_record(record):
        return {
            "transition_id": record["transition_id"],
            "request_id": record["request_id"],
            "event_id": record["event_id"],
            "event_type": record["event_type"],
            "payload": record["payload"],
        }

    @staticmethod
    def _build_snapshots(records):
        TaskJournal._validate_replay_contract(records)
        by_request = {}
        accumulated_payloads = {}
        for record in records:
            previous = by_request.get(record.request_id)
            if previous is not None and previous.event_id != record.event_id:
                raise JournalCorruptionError(
                    f"request_id {record.request_id} is recorded against Event "
                    f"{previous.event_id}, not {record.event_id}."
                )
            if record.event_type != "Accepted":
                prior_status = "Accepted" if previous is None else previous.status
                allowed = _ALLOWED_TRANSITIONS.get(prior_status, frozenset())
                if previous is not None and previous.latest_event_type == "Recovered":
                    allowed = frozenset({"CommitIntent", "FailureIntent", "RecoveryIntent"})
                if record.event_type not in allowed:
                    raise JournalCorruptionError(
                        f"Illegal Journal transition {prior_status} -> {record.event_type} "
                        f"for request {record.request_id}."
                    )
                try:
                    TaskJournal._validate_event_transition(previous, record.event_type, record.payload)
                except JournalTransitionConflict as exc:
                    raise JournalCorruptionError(str(exc)) from exc
            accumulated_payload = accumulated_payloads.setdefault(record.request_id, {})
            accumulated_payload.update(record.payload)
            status = TASK_STATUS_BY_EVENT[record.event_type]
            by_request[record.request_id] = TaskSnapshot(
                request_id=record.request_id,
                event_id=record.event_id,
                status=status,
                latest_event_type=record.event_type,
                latest_sequence=record.sequence,
                claim_token=accumulated_payload.get("claim_token"),
                worker_id=accumulated_payload.get("worker_id"),
                lease_until=accumulated_payload.get("lease_until"),
                revision=accumulated_payload.get(
                    "projected_revision",
                    accumulated_payload.get("expected_revision"),
                ),
                attempts=accumulated_payload.get("attempts"),
                error=accumulated_payload.get("error"),
                payload=dict(accumulated_payload),
            )
        return by_request

    @staticmethod
    def _validate_replay_contract(records):
        """Validate source links and fencing facts before exposing replay state."""
        by_transition = {}
        prior_by_request = {}
        recovery_intents = {}
        acknowledged_sources = {}

        for record in records:
            prior = prior_by_request.get(record.request_id, ())
            prior_status = "Accepted" if not prior else TASK_STATUS_BY_EVENT[prior[-1].event_type]
            payload = record.payload
            for payload_key, identity in (("request_id", record.request_id),
                                          ("event_id", record.event_id)):
                if payload_key in payload and payload[payload_key] != identity:
                    raise JournalCorruptionError(
                        f"{record.event_type} payload {payload_key} differs from Journal identity."
                    )

            if record.event_type == "Committed":
                if prior_status != "CommitPending":
                    raise JournalCorruptionError(
                        "Legacy Committed is only readable after CommitPending."
                    )

            if record.event_type == "CandidateReady":
                digest = payload.get("candidate_sha256")
                ready_claim = next(
                    (item for item in reversed(prior)
                     if item.event_type in {"Claimed", "Renewed", "Recovered"}),
                    None,
                )
                if (not isinstance(payload.get("candidate_ref"), str)
                        or not payload["candidate_ref"]
                        or not isinstance(digest, str)
                        or len(digest) != 64
                        or any(ch not in "0123456789abcdef" for ch in digest)
                        or isinstance(payload.get("producer_claim_token"), bool)
                        or not isinstance(payload.get("producer_claim_token"), int)
                        or payload["producer_claim_token"] < 1
                        or ready_claim is None
                        or payload["producer_claim_token"] != ready_claim.payload.get("claim_token")):
                    raise JournalCorruptionError(
                        "CandidateReady lacks a valid candidate identity or current producer fencing token."
                    )

            if record.event_type in {"RenewIntent", "FailureIntent"}:
                current_claim = next(
                    (item for item in reversed(prior)
                     if item.event_type in {"Claimed", "Renewed", "Recovered"}),
                    None,
                )
                if current_claim is None:
                    raise JournalCorruptionError(f"{record.event_type} has no confirmed current claim.")
                if (payload.get("claim_token") != current_claim.payload.get("claim_token")
                        or payload.get("worker_id") != current_claim.payload.get("worker_id")):
                    raise JournalCorruptionError(
                        f"{record.event_type} does not match the latest acknowledged fencing tuple."
                    )
                expected_revision = payload.get("expected_revision")
                if (isinstance(expected_revision, bool) or not isinstance(expected_revision, int)
                        or payload.get("projected_revision") != expected_revision + 1):
                    raise JournalCorruptionError(
                        f"{record.event_type} has an invalid expected/projected revision pair."
                    )

            if record.event_type == "CommitIntent":
                ready_record = next(
                    (item for item in reversed(prior) if item.event_type == "CandidateReady"),
                    None,
                )
                current_claim = next(
                    (item for item in reversed(prior)
                     if item.event_type in {"Claimed", "Renewed", "Recovered"}),
                    None,
                )
                if (ready_record is None or current_claim is None
                        or payload.get("candidate_ref") != ready_record.payload.get("candidate_ref")
                        or payload.get("candidate_sha256") != ready_record.payload.get("candidate_sha256")
                        or payload.get("producer_claim_token")
                        != ready_record.payload.get("producer_claim_token")
                        or payload.get("commit_claim_token") != current_claim.payload.get("claim_token")
                        or payload.get("worker_id") != current_claim.payload.get("worker_id")):
                    raise JournalCorruptionError(
                        "CommitIntent does not match CandidateReady and the current acknowledged claim."
                    )
                expected_revision = payload.get("expected_revision")
                if (isinstance(expected_revision, bool) or not isinstance(expected_revision, int)
                        or payload.get("projected_revision") != expected_revision + 1):
                    raise JournalCorruptionError(
                        "CommitIntent has an invalid expected/projected revision pair."
                    )

            expected_sources = ACK_SOURCE_TYPES.get(record.event_type)
            if expected_sources is not None:
                source_id = payload.get("source_intent_id")
                source = by_transition.get(source_id)
                if (not isinstance(source_id, str) or source is None
                        or source.event_type not in expected_sources
                        or source.request_id != record.request_id
                        or source.event_id != record.event_id
                        or source.sequence >= record.sequence):
                    raise JournalCorruptionError(
                        f"{record.event_type} has a missing, duplicate, or mismatched source_intent_id."
                    )
                TaskJournal._validate_ack_identity(source, record)
                previous_ack = acknowledged_sources.get(source_id)
                if previous_ack is not None and previous_ack.transition_id != record.transition_id:
                    raise JournalCorruptionError(
                        "A source intent cannot have more than one distinct acknowledgement."
                    )
                acknowledged_sources[source_id] = record

            if record.event_type in {"ClosedConflict", "Superseded"}:
                source_id = payload.get("source_intent_id")
                source = by_transition.get(source_id)
                if (not isinstance(source_id, str) or source is None
                        or source.event_type not in PENDING_INTENT_TYPES
                        or source.request_id != record.request_id
                        or source.event_id != record.event_id
                        or source.sequence >= record.sequence):
                    raise JournalCorruptionError(
                        f"{record.event_type} must reference one prior pending intent."
                    )

            if record.event_type == "Failed":
                source_id = payload.get("source_intent_id")
                source = by_transition.get(source_id)
                if (not isinstance(source_id, str) or source is None
                        or source.event_type not in {"FailureIntent", "RecoveryIntent"}
                        or source.request_id != record.request_id
                        or source.event_id != record.event_id
                        or source.sequence >= record.sequence):
                    raise JournalCorruptionError(
                        "Failed must reference one prior FailureIntent or RecoveryIntent."
                    )
                TaskJournal._validate_ack_identity(source, record)
                if source.event_type == "FailureIntent":
                    for key in ("error_code", "error_message"):
                        if payload.get(key) != source.payload.get(key):
                            raise JournalCorruptionError(
                                f"Failed acknowledgement {key} differs from FailureIntent."
                            )
                elif payload.get("reason") != source.payload.get("reason"):
                    raise JournalCorruptionError(
                        "Interrupted Failed acknowledgement reason differs from RecoveryIntent."
                    )
                previous_ack = acknowledged_sources.get(source_id)
                if previous_ack is not None and previous_ack.transition_id != record.transition_id:
                    raise JournalCorruptionError(
                        "A source intent cannot have more than one distinct acknowledgement."
                    )
                acknowledged_sources[source_id] = record

            if record.event_type == "RecoveryIntent":
                kind = payload.get("recovery_kind")
                if kind not in {"no_candidate_interruption", "candidate_adoption"}:
                    raise JournalCorruptionError("RecoveryIntent has an invalid recovery_kind.")
                source_id = payload.get("source_intent_id")
                source = by_transition.get(source_id)
                valid_sources = (
                    {"ClaimIntent", "RenewIntent", "FailureIntent"}
                    if kind == "no_candidate_interruption"
                    else {"CandidateReady", "CommitIntent", "Recovered", "RecoveryIntent"}
                )
                if (not isinstance(source_id, str) or source is None
                        or source.event_type not in valid_sources
                        or source.request_id != record.request_id
                        or source.event_id != record.event_id):
                    raise JournalCorruptionError(
                        "RecoveryIntent must reference exactly one prior source intent."
                    )
                round_id = payload.get("recovery_round_id")
                attempt_seq = payload.get("attempt_seq")
                if (not isinstance(round_id, str) or not round_id
                        or isinstance(attempt_seq, bool) or not isinstance(attempt_seq, int)
                        or attempt_seq < 1):
                    raise JournalCorruptionError("RecoveryIntent round/attempt identity is invalid.")
                if kind == "candidate_adoption":
                    candidate_ready = next(
                        (item for item in reversed(prior) if item.event_type == "CandidateReady"),
                        None,
                    )
                    if (candidate_ready is None
                            or payload.get("candidate_ref") != candidate_ready.payload.get("candidate_ref")
                            or payload.get("candidate_sha256") != candidate_ready.payload.get("candidate_sha256")
                            or payload.get("producer_claim_token")
                            != candidate_ready.payload.get("producer_claim_token")):
                        raise JournalCorruptionError(
                            "Candidate adoption RecoveryIntent differs from durable CandidateReady identity."
                        )
                    source_token = (
                        source.payload.get("claim_token")
                        if source.event_type == "Recovered"
                        else source.payload.get("commit_claim_token")
                        if source.event_type == "CommitIntent"
                        else payload.get("expired_claim_token")
                    )
                    if source_token is not None and payload.get("expired_claim_token") != source_token:
                        raise JournalCorruptionError(
                            "Candidate adoption RecoveryIntent uses a stale source fencing token."
                        )
                key = (record.request_id, kind, round_id)
                prior_attempts = recovery_intents.setdefault(key, [])
                if not prior_attempts:
                    if attempt_seq != 1 or payload.get("previous_transition_id") not in (None, ""):
                        raise JournalCorruptionError("The first RecoveryIntent attempt must be sequence 1.")
                    if kind == "candidate_adoption" and source.event_type == "RecoveryIntent":
                        raise JournalCorruptionError(
                            "A new candidate recovery round must be sourced by a confirmed Recovered event."
                        )
                    if kind == "candidate_adoption" and source.event_type == "Recovered":
                        if source.payload.get("source_intent_id") is None or not any(
                            item.event_type == "Recovered"
                            and item.payload.get("source_intent_id") == source.payload.get("source_intent_id")
                            for item in prior
                        ):
                            raise JournalCorruptionError(
                                "A new candidate recovery round must follow the prior Recovered acknowledgement."
                            )
                else:
                    previous = prior_attempts[-1]
                    if kind == "no_candidate_interruption":
                        raise JournalCorruptionError(
                            "No-candidate recovery retries must reuse the original RecoveryIntent."
                        )
                    if (attempt_seq != previous.payload.get("attempt_seq", 0) + 1
                            or payload.get("previous_transition_id") != previous.transition_id
                            or payload.get("supersedes_intent_id") != previous.transition_id):
                        raise JournalCorruptionError("Recovery adoption attempt chain is invalid.")
                prior_attempts.append(record)

            if record.event_type == "Recovered":
                source = by_transition[payload["source_intent_id"]]
                if source.payload.get("recovery_kind") != "candidate_adoption":
                    raise JournalCorruptionError("Recovered must acknowledge a candidate adoption.")
                if (payload.get("claim_token") != source.payload.get("expired_claim_token", 0) + 1
                        or payload.get("projected_revision") != source.payload.get("expected_revision", 0) + 1
                        or payload.get("attempts") != source.payload.get("attempts")):
                    raise JournalCorruptionError("Recovered fencing/revision/attempt projection is invalid.")

            if record.event_type == "Failed":
                source = by_transition[payload["source_intent_id"]]
                if source.event_type == "RecoveryIntent" and source.payload.get("recovery_kind") != "no_candidate_interruption":
                    raise JournalCorruptionError("Failed from RecoveryIntent requires no-candidate interruption.")

            by_transition[record.transition_id] = record
            prior_by_request[record.request_id] = prior + (record,)

    @staticmethod
    def _validate_ack_identity(source, acknowledgement):
        source_payload = source.payload
        ack_payload = acknowledgement.payload
        if source.request_id != acknowledgement.request_id or source.event_id != acknowledgement.event_id:
            raise JournalCorruptionError("Acknowledgement identity differs from its source intent.")
        aliases = (
            ("claim_token", "claim_token"),
            ("expired_claim_token", "expired_claim_token"),
            ("producer_claim_token", "producer_claim_token"),
            ("commit_claim_token", "commit_claim_token"),
            ("worker_id", "worker_id"),
            ("lease_until", "lease_until"),
            ("candidate_ref", "candidate_ref"),
            ("candidate_sha256", "candidate_sha256"),
            ("report_ref", "report_ref"),
            ("diagnosis_sha256", "diagnosis_sha256"),
        )
        for source_key, ack_key in aliases:
            if source_key in source_payload:
                if ack_key not in ack_payload:
                    raise JournalCorruptionError(
                        f"Acknowledgement is missing source identity field {ack_key}."
                    )
                expected_value = source_payload[source_key]
                if acknowledgement.event_type == "Recovered" and ack_key == "worker_id":
                    expected_value = source_payload.get("recovery_worker_id")
                if expected_value != ack_payload[ack_key]:
                    raise JournalCorruptionError(
                        f"Acknowledgement {ack_key} differs from its source intent."
                    )
        expected_revision = source_payload.get("expected_revision")
        acknowledgement_revision = ack_payload.get("expected_revision")
        projected_revision = ack_payload.get("projected_revision")
        if expected_revision is not None:
            if (isinstance(expected_revision, bool) or not isinstance(expected_revision, int)
                    or acknowledgement_revision != expected_revision
                    or isinstance(projected_revision, bool) or not isinstance(projected_revision, int)
                    or projected_revision != expected_revision + 1):
                raise JournalCorruptionError(
                    "Acknowledgement projected revision is not expected_revision + 1."
                )

    @staticmethod
    def _validate_event_transition(prior_task, event_type, payload):
        if (prior_task is not None and prior_task.status == "CommitPending"
                and event_type == "FailureIntent"):
            if payload.get("error_code") != "CandidateIntegrityFailure":
                raise JournalTransitionConflict(
                    "CommitPending may enter FailureIntent only for CandidateIntegrityFailure."
                )
            if not payload.get("candidate_ref") or not payload.get("candidate_sha256"):
                raise JournalTransitionConflict(
                    "CandidateIntegrityFailure after CommitIntent must identify the invalid candidate."
                )

    def _quarantine_partial_tail(self, partial):
        suffix = f".partial.{datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')}.{uuid.uuid4().hex}"
        quarantine_path = self.path + suffix
        flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL
        try:
            descriptor = os.open(quarantine_path, flags, 0o600)
            try:
                view = memoryview(partial)
                while view:
                    written = os.write(descriptor, view)
                    if written <= 0:
                        raise OSError("Unable to write quarantined Journal tail.")
                    view = view[written:]
                os.fsync(descriptor)
            finally:
                os.close(descriptor)

            with open(self.path, "r+b") as journal_file:
                journal_file.truncate(os.path.getsize(self.path) - len(partial))
                journal_file.flush()
                os.fsync(journal_file.fileno())
        except OSError as exc:
            raise JournalRepairError(
                f"Could not quarantine and repair incomplete Journal tail: {exc}"
            ) from exc
        return quarantine_path

    def _read_and_replay_locked(self):
        if not os.path.exists(self.path):
            return JournalReplayResult(records=(), tasks={})
        try:
            with open(self.path, "rb") as journal_file:
                raw = journal_file.read()
        except OSError as exc:
            raise TaskJournalError(f"Could not read Task Journal: {exc}") from exc

        repaired = False
        discarded = 0
        quarantine_path = None
        if raw and not raw.endswith(b"\n"):
            final_newline = raw.rfind(b"\n")
            valid_bytes = raw[: final_newline + 1] if final_newline >= 0 else b""
            partial = raw[len(valid_bytes):]
            if partial:
                quarantine_path = self._quarantine_partial_tail(partial)
                raw = valid_bytes
                repaired = True
                discarded = len(partial)

        records = []
        previous_hash = ""
        expected_sequence = 1
        seen_transition_ids = set()
        for line_number, line in enumerate(raw.splitlines(), start=1):
            if not line:
                raise JournalCorruptionError(
                    f"Blank Journal record at line {line_number}; refusing silent skip."
                )
            try:
                stored = json.loads(line.decode("utf-8"))
            except (UnicodeDecodeError, json.JSONDecodeError) as exc:
                raise JournalCorruptionError(
                    f"Invalid complete Journal record at line {line_number}: {exc}"
                ) from exc
            required = {
                "sequence", "transition_id", "request_id", "event_id", "event_type",
                "timestamp_utc", "payload", "previous_hash", "record_hash",
            }
            if not isinstance(stored, dict) or set(stored) != required:
                raise JournalCorruptionError(
                    f"Journal record at line {line_number} has an invalid field set."
                )
            string_fields = (
                "transition_id", "request_id", "event_id", "event_type",
                "timestamp_utc", "previous_hash", "record_hash",
            )
            if any(not isinstance(stored[field], str) for field in string_fields):
                raise JournalCorruptionError(
                    f"Journal record at line {line_number} has invalid field types."
                )
            if (
                isinstance(stored["sequence"], bool)
                or not isinstance(stored["sequence"], int)
                or stored["sequence"] < 1
            ):
                raise JournalCorruptionError(
                    f"Journal sequence at line {line_number} must be a positive integer."
                )
            if stored["sequence"] != expected_sequence:
                raise JournalCorruptionError(
                    f"Journal sequence mismatch at line {line_number}: "
                    f"expected {expected_sequence}, got {stored['sequence']}."
                )
            if stored["previous_hash"] != previous_hash:
                raise JournalCorruptionError(
                    f"Journal hash chain mismatch at line {line_number}."
                )
            if stored["event_type"] not in JOURNAL_EVENT_TYPES:
                raise JournalCorruptionError(
                    f"Unknown Journal event type at line {line_number}: {stored['event_type']!r}."
                )
            if not isinstance(stored["payload"], dict):
                raise JournalCorruptionError(
                    f"Journal payload at line {line_number} must be an object."
                )
            if stored["transition_id"] in seen_transition_ids:
                raise JournalCorruptionError(
                    f"Duplicate transition_id at line {line_number}: "
                    f"{stored['transition_id']!r}."
                )
            seen_transition_ids.add(stored["transition_id"])
            unhashed = {key: value for key, value in stored.items() if key != "record_hash"}
            expected_hash = _record_hash(unhashed)
            if stored["record_hash"] != expected_hash:
                raise JournalCorruptionError(
                    f"Journal checksum mismatch at line {line_number}."
                )
            try:
                self._validate_identity(stored["request_id"], stored["event_id"])
                self._validate_transition_id(stored["transition_id"])
                timestamp = datetime.fromisoformat(stored["timestamp_utc"].replace("Z", "+00:00"))
                if timestamp.tzinfo is None:
                    raise ValueError("timestamp must include a timezone")
            except (AttributeError, TypeError, ValueError) as exc:
                raise JournalCorruptionError(
                    f"Invalid identity or timestamp at line {line_number}: {exc}"
                ) from exc

            records.append(JournalRecord(**stored))
            previous_hash = stored["record_hash"]
            expected_sequence += 1

        tasks = self._build_snapshots(records)
        return JournalReplayResult(
            records=tuple(records),
            tasks=tasks,
            repaired_partial_tail=repaired,
            discarded_partial_bytes=discarded,
            quarantine_path=quarantine_path,
        )

    def replay(self):
        """Validate and replay all records; quarantine only an incomplete final tail."""
        with self._locked():
            return self._read_and_replay_locked()

    def get_task(self, request_id):
        replay = self.replay()
        return replay.tasks.get(request_id)

    def get_events(self, request_id=None):
        replay = self.replay()
        if request_id is None:
            return replay.records
        return tuple(record for record in replay.records if record.request_id == request_id)

    def list_tasks(self):
        replay = self.replay()
        return dict(replay.tasks)

    def _sync_existing_locked(self):
        try:
            descriptor = os.open(self.path, os.O_RDWR)
            try:
                os.fsync(descriptor)
            finally:
                os.close(descriptor)
        except OSError as exc:
            raise JournalWriteError(f"Could not fsync existing Task Journal: {exc}") from exc

    def _append_locked(self, request_id, event_id, event_type, payload, transition_id, replay):
        existing_by_id = {
            record.transition_id: record
            for record in replay.records
        }
        existing = existing_by_id.get(transition_id)
        if existing is not None:
            candidate = {
                "transition_id": transition_id,
                "request_id": request_id,
                "event_id": event_id,
                "event_type": event_type,
                "payload": payload,
            }
            recorded = {
                "transition_id": existing.transition_id,
                "request_id": existing.request_id,
                "event_id": existing.event_id,
                "event_type": existing.event_type,
                "payload": existing.payload,
            }
            if candidate != recorded:
                raise JournalTransitionConflict(
                    f"transition_id {transition_id} was replayed with different contents."
                )
            self._sync_existing_locked()
            return JournalAppendResult(existing, replay.tasks[request_id], True)

        prior_task = replay.tasks.get(request_id)
        if prior_task is not None and prior_task.event_id != event_id:
            raise IdempotencyKeyConflict(
                f"request_id {request_id} is already bound to Event {prior_task.event_id}."
            )
        if prior_task is None and event_type != "Accepted":
            raise JournalTransitionConflict(
                f"request_id {request_id} must be accepted before {event_type}."
            )
        if prior_task is not None and event_type == "Accepted":
            self._sync_existing_locked()
            latest = next(
                record for record in reversed(replay.records)
                if record.request_id == request_id
            )
            return JournalAppendResult(latest, prior_task, True)
        if event_type != "Accepted":
            prior_status = "Accepted" if prior_task is None else prior_task.status
            allowed = _ALLOWED_TRANSITIONS.get(prior_status, frozenset())
            if prior_task is not None and prior_task.latest_event_type == "Recovered":
                allowed = frozenset({"CommitIntent", "FailureIntent", "RecoveryIntent"})
            if event_type not in allowed:
                raise JournalTransitionConflict(
                    f"Illegal Journal transition {prior_status} -> {event_type}."
                )
            self._validate_event_transition(prior_task, event_type, payload)

        timestamp = _utc_now()
        body = {
            "sequence": len(replay.records) + 1,
            "transition_id": transition_id,
            "request_id": request_id,
            "event_id": event_id,
            "event_type": event_type,
            "timestamp_utc": timestamp,
            "payload": payload,
            "previous_hash": replay.records[-1].record_hash if replay.records else "",
        }
        record = dict(body)
        record["record_hash"] = _record_hash(body)
        encoded = (_canonical_json(record) + "\n").encode("utf-8")
        # Validate the complete transition before touching the Journal. In
        # particular, a missing/misrouted Ack source must never be fsynced and
        # only discovered afterward by snapshot reconstruction.
        appended = JournalRecord(**record)
        updated_records = replay.records + (appended,)
        updated_tasks = self._build_snapshots(updated_records)
        os.makedirs(os.path.dirname(self.path) or ".", exist_ok=True)
        descriptor = None
        try:
            descriptor = os.open(self.path, os.O_WRONLY | os.O_CREAT | os.O_APPEND, 0o600)
            view = memoryview(encoded)
            while view:
                written = os.write(descriptor, view)
                if written <= 0:
                    raise OSError("Journal append made no forward progress.")
                view = view[written:]
            os.fsync(descriptor)
        except OSError as exc:
            raise JournalWriteError(f"Task Journal append/fsync failed: {exc}") from exc
        finally:
            if descriptor is not None:
                os.close(descriptor)

        return JournalAppendResult(appended, updated_tasks[request_id], False)

    def accept(self, request_id, event_id, payload=None):
        """Durably accept one request; same request/Event is idempotent."""
        self._validate_identity(request_id, event_id)
        payload = {} if payload is None else payload
        if not isinstance(payload, dict):
            raise TypeError("payload must be a dictionary.")
        _canonical_json(payload)  # Fail before acquiring the lock if not JSON serializable.
        transition_id = str(uuid.uuid5(uuid.NAMESPACE_URL, f"ai-iot-task-accepted:{request_id}"))
        with self._locked():
            replay = self._read_and_replay_locked()
            prior = replay.tasks.get(request_id)
            if prior is not None:
                if prior.event_id != event_id:
                    raise IdempotencyKeyConflict(
                        f"request_id {request_id} is already bound to Event {prior.event_id}."
                    )
                accepted_record = next(
                    record for record in replay.records
                    if record.request_id == request_id and record.event_type == "Accepted"
                )
                if accepted_record.payload != payload:
                    raise IdempotencyKeyConflict(
                        f"request_id {request_id} was replayed with a different request payload."
                    )
                self._sync_existing_locked()
                latest = next(
                    record for record in reversed(replay.records)
                    if record.request_id == request_id
                )
                return JournalAppendResult(latest, prior, True)
            return self._append_locked(
                request_id, event_id, "Accepted", payload, transition_id, replay
            )

    def append_transition(
        self, event_type, *, request_id, event_id, transition_id, payload=None
    ):
        """Append one lifecycle record using a stable caller-provided replay key."""
        self._validate_identity(request_id, event_id)
        self._validate_transition_id(transition_id)
        if event_type not in JOURNAL_EVENT_TYPES or event_type == "Accepted":
            raise ValueError(f"Unsupported lifecycle event type: {event_type!r}.")
        if event_type == "Committed":
            raise JournalTransitionConflict("Committed is read-only legacy data; append CommitConfirmed instead.")
        payload = {} if payload is None else payload
        if not isinstance(payload, dict):
            raise TypeError("payload must be a dictionary.")
        _canonical_json(payload)
        with self._locked():
            replay = self._read_and_replay_locked()
            return self._append_locked(
                request_id, event_id, event_type, payload, transition_id, replay
            )
