"""Immutable, request-scoped persistence for diagnosis candidates.

Candidate bytes are canonical UTF-8 JSON.  The digest is over the complete
candidate envelope (the digest itself is deliberately not embedded in it).
"""

import hashlib
import json
import os
import tempfile
import threading
import time
import uuid
from contextlib import contextmanager
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path


class CandidateStoreError(RuntimeError):
    """Base class for candidate persistence and verification failures."""


class CandidateConflict(CandidateStoreError):
    """A request/producer identity already has different candidate content."""


class CandidateIntegrityError(CandidateStoreError):
    """A candidate reference, envelope, or content digest is invalid."""


@dataclass(frozen=True)
class StoredCandidate:
    candidate_ref: str
    candidate_sha256: str
    envelope: dict


def _canonical_bytes(value):
    return json.dumps(
        value, ensure_ascii=False, sort_keys=True, separators=(",", ":")
    ).encode("utf-8")


_candidate_registry_guard = threading.Lock()
_candidate_thread_locks = {}


@contextmanager
def _request_file_lock(path, timeout_seconds=10.0):
    key = os.path.abspath(path).casefold()
    with _candidate_registry_guard:
        lock = _candidate_thread_locks.setdefault(key, threading.RLock())
    if not lock.acquire(timeout=timeout_seconds):
        raise CandidateStoreError("Timed out waiting for candidate request lock.")
    stream = None
    acquired = False
    try:
        stream = open(path, "a+b")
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
                acquired = True
                break
            except (OSError, BlockingIOError) as exc:
                if time.monotonic() >= deadline:
                    raise CandidateStoreError("Timed out waiting for candidate request lock.") from exc
                time.sleep(0.02)
        yield
    finally:
        if stream is not None:
            if acquired:
                try:
                    stream.seek(0)
                    if os.name == "nt":
                        import msvcrt
                        msvcrt.locking(stream.fileno(), msvcrt.LK_UNLCK, 1)
                    else:
                        import fcntl
                        fcntl.flock(stream.fileno(), fcntl.LOCK_UN)
                finally:
                    stream.close()
            else:
                stream.close()
        lock.release()


class DiagnosisCandidateStore:
    """Persist immutable Candidate envelopes and content-addressed reports."""

    REQUIRED_FIELDS = frozenset({
        "schema_version", "event_id", "request_id", "producer_claim_token",
        "created_at_utc", "structured_diagnosis", "report_markdown",
    })

    def __init__(self, root_dir, report_root=None):
        self.root = Path(root_dir).resolve()
        self.report_root = Path(report_root).resolve() if report_root else self.root.parent.parent / "reports"

    @staticmethod
    def _validate_envelope(envelope):
        if not isinstance(envelope, dict) or set(envelope) != DiagnosisCandidateStore.REQUIRED_FIELDS:
            raise CandidateIntegrityError("Candidate envelope has an invalid field set.")
        if envelope["schema_version"] != 1:
            raise CandidateIntegrityError("Unsupported candidate schema_version.")
        for key in ("event_id", "request_id", "created_at_utc", "report_markdown"):
            if not isinstance(envelope[key], str) or not envelope[key]:
                raise CandidateIntegrityError(f"Candidate {key} must be a non-empty string.")
        try:
            request_uuid = uuid.UUID(envelope["request_id"])
            if str(request_uuid) != envelope["request_id"] or request_uuid.version != 4:
                raise ValueError
        except (ValueError, AttributeError) as exc:
            raise CandidateIntegrityError("Candidate request_id must be a canonical UUID4.") from exc
        try:
            created = datetime.fromisoformat(envelope["created_at_utc"].replace("Z", "+00:00"))
            if created.tzinfo is None or created.utcoffset() != timezone.utc.utcoffset(created):
                raise ValueError
        except (TypeError, ValueError) as exc:
            raise CandidateIntegrityError("created_at_utc must be timezone-aware UTC.") from exc
        token = envelope["producer_claim_token"]
        if isinstance(token, bool) or not isinstance(token, int) or token < 1:
            raise CandidateIntegrityError("producer_claim_token must be a positive integer.")
        if not isinstance(envelope["structured_diagnosis"], dict):
            raise CandidateIntegrityError("structured_diagnosis must be an object.")
        if str(envelope["structured_diagnosis"].get("event_id", "")) != envelope["event_id"]:
            raise CandidateIntegrityError("structured_diagnosis event_id does not match the candidate.")

    @staticmethod
    def report_reference(request_id, digest):
        try:
            parsed = uuid.UUID(request_id)
        except (ValueError, TypeError, AttributeError) as exc:
            raise CandidateIntegrityError("Invalid request_id for report reference.") from exc
        if (str(parsed) != request_id or parsed.version != 4
                or not isinstance(digest, str) or len(digest) != 64
                or any(ch not in "0123456789abcdef" for ch in digest)):
            raise CandidateIntegrityError("Invalid identity for report reference.")
        return f"reports/diagnosis/{request_id}/{digest}.md"

    def _request_dir(self, request_id, producer_claim_token):
        path = (self.root / request_id / f"producer-{producer_claim_token}").resolve()
        if self.root not in path.parents:
            raise CandidateIntegrityError("Candidate path escapes the configured root.")
        return path

    @staticmethod
    def _atomic_install(path, data):
        path.parent.mkdir(parents=True, exist_ok=True)
        fd, temp_name = tempfile.mkstemp(prefix=".candidate-", suffix=".tmp", dir=path.parent)
        try:
            with os.fdopen(fd, "wb") as stream:
                stream.write(data)
                stream.flush()
                os.fsync(stream.fileno())
            try:
                # Creating a hard link installs the complete inode atomically and
                # fails if the immutable destination already exists.
                os.link(temp_name, path)
            except FileExistsError:
                with open(path, "rb") as existing:
                    if existing.read() != data:
                        raise CandidateConflict("Content-addressed candidate already contains different bytes.")
            finally:
                if os.path.exists(temp_name):
                    os.unlink(temp_name)
        except Exception:
            if os.path.exists(temp_name):
                os.unlink(temp_name)
            raise

    def save(self, envelope):
        self._validate_envelope(envelope)
        data = _canonical_bytes(envelope)
        digest = hashlib.sha256(data).hexdigest()
        request_dir = self._request_dir(envelope["request_id"], envelope["producer_claim_token"])
        request_dir.mkdir(parents=True, exist_ok=True)
        request_root = (self.root / envelope["request_id"]).resolve()
        with _request_file_lock(request_root / ".candidate.lock"):
            return self._save_locked(envelope, data, digest, request_dir, request_root)

    def _save_locked(self, envelope, data, digest, request_dir, request_root):
        # The request ID is the idempotency scope, even if a retry arrives with
        # a different producer token. Recovery never creates a second candidate.
        for existing_path in request_root.glob("producer-*/*.json"):
            if existing_path.stem != digest:
                raise CandidateConflict("This request already has different candidate content.")
            with open(existing_path, "rb") as existing:
                if existing.read() != data:
                    raise CandidateConflict("This request already has different candidate bytes.")
            stored = self.read(self.reference_for(existing_path), expected_sha256=digest,
                               expected_request_id=envelope["request_id"],
                               expected_event_id=envelope["event_id"])
            return stored
        path = request_dir / f"{digest}.json"
        self._atomic_install(path, data)
        stored = self.read(self.reference_for(path), expected_sha256=digest)
        return stored

    def reference_for(self, path):
        path = Path(path).resolve()
        try:
            return path.relative_to(self.root).as_posix()
        except ValueError as exc:
            raise CandidateIntegrityError("Candidate path escapes the configured root.") from exc

    def read(self, candidate_ref, *, expected_sha256=None, expected_request_id=None,
             expected_event_id=None, expected_producer_claim_token=None):
        if not isinstance(candidate_ref, str) or not candidate_ref:
            raise CandidateIntegrityError("candidate_ref must be a non-empty relative path.")
        path = (self.root / Path(candidate_ref)).resolve()
        if self.root not in path.parents or path.suffix != ".json":
            raise CandidateIntegrityError("Candidate reference is outside the configured root.")
        digest = path.stem
        if len(digest) != 64 or any(char not in "0123456789abcdef" for char in digest):
            raise CandidateIntegrityError("Candidate reference has an invalid SHA-256 component.")
        try:
            data = path.read_bytes()
        except OSError as exc:
            raise CandidateIntegrityError(f"Candidate file cannot be read: {exc}") from exc
        actual = hashlib.sha256(data).hexdigest()
        if actual != digest or (expected_sha256 is not None and actual != expected_sha256):
            raise CandidateIntegrityError("Candidate SHA-256 does not match its reference.")
        try:
            envelope = json.loads(data.decode("utf-8"))
        except (UnicodeDecodeError, json.JSONDecodeError) as exc:
            raise CandidateIntegrityError("Candidate is not valid UTF-8 JSON.") from exc
        self._validate_envelope(envelope)
        expected_path = self._request_dir(envelope["request_id"], envelope["producer_claim_token"]) / f"{actual}.json"
        if path != expected_path.resolve():
            raise CandidateIntegrityError("Candidate path identity does not match its envelope.")
        checks = (
            (expected_request_id, envelope["request_id"], "request_id"),
            (expected_event_id, envelope["event_id"], "event_id"),
            (expected_producer_claim_token, envelope["producer_claim_token"], "producer_claim_token"),
        )
        for expected, observed, name in checks:
            if expected is not None and expected != observed:
                raise CandidateIntegrityError(f"Candidate {name} does not match the Journal identity.")
        return StoredCandidate(candidate_ref=self.reference_for(path), candidate_sha256=actual,
                               envelope=envelope)

    def find_request_candidate(self, request_id, producer_claim_token):
        directory = self._request_dir(request_id, producer_claim_token)
        if not directory.exists():
            return None
        paths = sorted(directory.glob("*.json"))
        if len(paths) > 1:
            raise CandidateIntegrityError("Multiple candidate files exist for one request/producer claim.")
        if not paths:
            return None
        return self.read(self.reference_for(paths[0]), expected_request_id=request_id,
                         expected_producer_claim_token=producer_claim_token)

    def quarantine(self, candidate_ref, reason):
        """Move a safely addressable invalid candidate aside without overwriting."""
        if not isinstance(candidate_ref, str) or not candidate_ref:
            return None
        source = (self.root / Path(candidate_ref)).resolve()
        if self.root not in source.parents or not source.is_file():
            return None
        quarantine_dir = self.root / "quarantine"
        quarantine_dir.mkdir(parents=True, exist_ok=True)
        target = quarantine_dir / f"{source.stem}.{uuid.uuid4().hex}.invalid.json"
        try:
            os.replace(source, target)
        except OSError:
            return None
        reason_path = target.with_suffix(".reason.txt")
        try:
            with open(reason_path, "x", encoding="utf-8") as stream:
                stream.write(str(reason)[:4000])
                stream.flush()
                os.fsync(stream.fileno())
        except OSError:
            # The candidate remains quarantined; caller surfaces missing reason
            # metadata as a runtime error and never treats it as valid content.
            return target
        return target

    def publish_report(self, candidate):
        stored = candidate if isinstance(candidate, StoredCandidate) else self.read(candidate)
        envelope = stored.envelope
        relative_ref = self.report_reference(envelope["request_id"], stored.candidate_sha256)
        parts = relative_ref.split("/")
        if not parts or parts[0] != "reports":
            raise CandidateIntegrityError("Generated report reference has an invalid root component.")
        path = self.report_root.joinpath(*parts[1:]).resolve()
        root = self.report_root.resolve()
        if root not in path.parents:
            raise CandidateIntegrityError("Report reference escapes the configured report root.")
        report_bytes = envelope["report_markdown"].encode("utf-8")
        try:
            self._atomic_install(path, report_bytes)
        except CandidateConflict:
            with open(path, "rb") as existing:
                if existing.read() != report_bytes:
                    raise CandidateConflict("Published report path contains different bytes.")
        return relative_ref
