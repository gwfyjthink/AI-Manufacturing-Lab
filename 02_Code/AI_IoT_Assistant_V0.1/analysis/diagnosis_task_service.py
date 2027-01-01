"""Single-instance loopback service for durable diagnosis task lifecycles.

The optional integrated dependencies keep infrastructure-only callers
compatible while allowing an explicitly configured service to coordinate the
Task Journal, Event Repository, Candidate Store, Agent, and diagnosis projection.
"""

import hmac
import hashlib
import json
import os
import socket
import secrets
import threading
import time
import uuid
from concurrent.futures import ThreadPoolExecutor
from dataclasses import asdict, dataclass, field
from datetime import datetime, timedelta, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

from analysis.diagnosis_task_store import (
    IdempotencyKeyConflict,
    JournalTransitionConflict,
    TaskJournal,
    TaskJournalError,
)
from analysis import anomaly_event_repository as event_repository
from analysis.diagnosis_candidate_store import (
    CandidateConflict,
    CandidateIntegrityError,
    DiagnosisCandidateStore,
)
from analysis.diagnosis_repository import publish_task_diagnosis


DEFAULT_LOCK_TIMEOUT_SECONDS = 1.0
LOCK_RETRY_SECONDS = 0.05
MAX_REQUEST_BYTES = 16 * 1024
_held_lock_paths = set()
_held_lock_guard = threading.Lock()


class TaskServiceError(RuntimeError):
    """Base class for Task Service infrastructure failures."""


class ServiceAlreadyRunning(TaskServiceError):
    """Another service instance already owns the single-instance lock."""


class ServiceNotRunning(TaskServiceError):
    """An operation requiring a started service was requested too early."""


class ServiceDraining(TaskServiceError):
    """The service has stopped admitting new task requests."""


class ServiceInstanceLock:
    """Stable sidecar lock held for the complete Service process lifetime."""

    def __init__(self, lock_path, timeout_seconds=DEFAULT_LOCK_TIMEOUT_SECONDS):
        self.path = os.path.abspath(os.fspath(lock_path))
        self.timeout_seconds = float(timeout_seconds)
        if self.timeout_seconds < 0:
            raise ValueError("timeout_seconds cannot be negative.")
        self._file = None
        self._registered = False
        self._state_lock = threading.Lock()
        self._local_key = os.path.normcase(self.path)

    def acquire(self):
        with self._state_lock:
            if self._file is not None:
                return
            os.makedirs(os.path.dirname(self.path) or ".", exist_ok=True)
            with _held_lock_guard:
                if self._local_key in _held_lock_paths:
                    raise ServiceAlreadyRunning(
                        "A Task Service already holds this lock in this process."
                    )
                _held_lock_paths.add(self._local_key)
                self._registered = True
            lock_file = None
            locked = False
            try:
                lock_file = open(self.path, "a+b")
                lock_file.seek(0, os.SEEK_END)
                if lock_file.tell() == 0:
                    lock_file.write(b"0")
                    lock_file.flush()
                deadline = time.monotonic() + self.timeout_seconds
                while True:
                    try:
                        lock_file.seek(0)
                        if os.name == "nt":
                            import msvcrt
                            msvcrt.locking(lock_file.fileno(), msvcrt.LK_NBLCK, 1)
                        else:
                            import fcntl
                            fcntl.flock(lock_file.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
                        locked = True
                        self._file = lock_file
                        return
                    except (OSError, BlockingIOError) as exc:
                        if time.monotonic() >= deadline:
                            raise ServiceAlreadyRunning(
                                "Another Task Service owns the process lock."
                            ) from exc
                        time.sleep(LOCK_RETRY_SECONDS)
            except Exception:
                try:
                    if lock_file is not None:
                        if locked:
                            self._unlock_file(lock_file)
                        else:
                            lock_file.close()
                finally:
                    self._file = None
                    self._release_registration()
                raise

    def _release_registration(self):
        if not self._registered:
            return
        with _held_lock_guard:
            _held_lock_paths.discard(self._local_key)
            self._registered = False

    @staticmethod
    def _unlock_file(lock_file):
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

    def release(self):
        with self._state_lock:
            lock_file, self._file = self._file, None
            try:
                if lock_file is not None:
                    self._unlock_file(lock_file)
            finally:
                self._release_registration()


@dataclass(frozen=True)
class TaskServiceAddress:
    host: str
    port: int
    token: str = field(repr=False)

    @property
    def base_url(self):
        return f"http://{self.host}:{self.port}"


class _LoopbackHTTPServer(ThreadingHTTPServer):
    daemon_threads = False
    block_on_close = True
    allow_reuse_address = False


class DiagnosisTaskService:
    """Lifecycle and authenticated loopback API over an explicit TaskJournal."""

    HOST = "127.0.0.1"

    @classmethod
    def for_project(cls, journal_path, lock_path, *, port=0, **options):
        """Build an integrated service using the project's existing stores.

        The factory is explicit because constructing a service in tests must
        never silently attach it to formal CSV or diagnosis data.
        """
        candidate_root = os.path.join(event_repository.DATA_DIR, "diagnosis_candidates")
        report_root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "reports")
        return cls(
            TaskJournal(journal_path), lock_path, port=port,
            repository=event_repository,
            candidate_store=DiagnosisCandidateStore(candidate_root, report_root),
            diagnosis_publisher=publish_task_diagnosis,
            **options,
        )

    def __init__(
        self, journal, lock_path, port=0,
        lock_timeout_seconds=DEFAULT_LOCK_TIMEOUT_SECONDS, *,
        repository=None, candidate_store=None, diagnosis_publisher=None,
        agent=None, worker_id=None, max_workers=2, lease_seconds=300,
        renew_interval_seconds=60, clock=None,
    ):
        if not isinstance(journal, TaskJournal):
            raise TypeError("journal must be a TaskJournal instance.")
        if not isinstance(port, int) or isinstance(port, bool) or not 0 <= port <= 65535:
            raise ValueError("port must be an integer from 0 through 65535.")
        self.journal = journal
        self.lock_path = os.path.abspath(os.fspath(lock_path))
        self.port = port
        self.lock_timeout_seconds = lock_timeout_seconds
        self._guard = threading.RLock()
        self._condition = threading.Condition(self._guard)
        self._lifecycle_lock = threading.Lock()
        self._inflight_accepts = 0
        self._state = "stopped"
        self._token = None
        self._server = None
        self._server_thread = None
        self._instance_lock = None
        self._startup_tasks = {}
        self.repository = repository
        self.candidate_store = candidate_store
        self.diagnosis_publisher = diagnosis_publisher or publish_task_diagnosis
        self.agent = agent
        self.worker_id = worker_id or f"{socket.gethostname()}:{os.getpid()}:{uuid.uuid4()}"
        self.max_workers = int(max_workers)
        self.lease_seconds = float(lease_seconds)
        self.renew_interval_seconds = float(renew_interval_seconds)
        if self.max_workers < 1 or self.lease_seconds <= 0 or self.renew_interval_seconds <= 0:
            raise ValueError("Worker and lease settings must be positive.")
        self._clock = clock or (lambda: datetime.now(timezone.utc))
        self._executor = None
        self._scheduled = set()
        self._runtime_errors = {}
        self._scheduled_guard = threading.Lock()
        self._request_guards = {}
        self._request_guards_guard = threading.Lock()
        self._recovery_stop = threading.Event()
        self._recovery_guard = threading.Lock()
        self._recovery_thread = None
        self._recovery_interval_seconds = min(30.0, max(1.0, self.renew_interval_seconds))

    @property
    def state(self):
        with self._guard:
            return self._state

    @property
    def token(self):
        """Ephemeral random token; never persisted or written to service logs."""
        with self._guard:
            if self._token is None:
                raise ServiceNotRunning("The service token is available only after start().")
            return self._token

    @property
    def address(self):
        with self._guard:
            if self._server is None:
                raise ServiceNotRunning("The service has not started.")
            host, port = self._server.server_address[:2]
            return TaskServiceAddress(host=host, port=port, token=self.token)

    @property
    def startup_tasks(self):
        with self._guard:
            return dict(self._startup_tasks)

    def _make_handler(self):
        service = self

        class Handler(BaseHTTPRequestHandler):
            protocol_version = "HTTP/1.1"

            def setup(self):
                super().setup()
                self.connection.settimeout(5.0)

            def log_message(self, _format, *_args):
                # Do not emit request paths or other request metadata from this API.
                return

            def _send_json(self, status, value):
                body = json.dumps(value, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
                self.send_response(status)
                self.send_header("Content-Type", "application/json; charset=utf-8")
                self.send_header("Content-Length", str(len(body)))
                self.send_header("Connection", "close")
                self.end_headers()
                self.wfile.write(body)
                self.close_connection = True

            def _authorized(self):
                supplied = self.headers.get("Authorization", "")
                expected = "Bearer " + service.token
                if not supplied.isascii():
                    return False
                return hmac.compare_digest(supplied, expected)

            def _read_json(self):
                raw_length = self.headers.get("Content-Length")
                try:
                    length = int(raw_length)
                except (TypeError, ValueError):
                    raise ValueError("Content-Length must be a valid integer.")
                if length < 0 or length > MAX_REQUEST_BYTES:
                    raise ValueError("Request body exceeds the configured size limit.")
                raw = self.rfile.read(length)
                try:
                    value = json.loads(raw.decode("utf-8"))
                except (UnicodeDecodeError, json.JSONDecodeError) as exc:
                    raise ValueError("Request body must contain valid UTF-8 JSON.") from exc
                if not isinstance(value, dict):
                    raise ValueError("Request body must be a JSON object.")
                return value

            def do_GET(self):
                if not self._authorized():
                    self._send_json(401, {"error": "unauthorized"})
                    return
                if self.path == "/health":
                    self._send_json(200, {"state": service.state, "host": service.HOST})
                    return
                prefix = "/tasks/"
                if self.path.startswith(prefix):
                    request_id = self.path[len(prefix):]
                    try:
                        parsed = uuid.UUID(request_id)
                        if str(parsed) != request_id or parsed.version != 4:
                            raise ValueError
                    except (ValueError, AttributeError):
                        self._send_json(400, {"error": "request_id must be a canonical UUID4."})
                        return
                    try:
                        task = service.get_status(request_id)
                    except TaskJournalError:
                        self._send_json(503, {"error": "journal_unavailable"})
                        return
                    if task is None:
                        self._send_json(404, {"error": "task_not_found"})
                    else:
                        result = asdict(task)
                        with service._guard:
                            runtime_error = service._runtime_errors.get(request_id)
                        if runtime_error:
                            result["runtime_error"] = runtime_error
                        self._send_json(200, result)
                    return
                self._send_json(404, {"error": "not_found"})

            def do_POST(self):
                if not self._authorized():
                    self._send_json(401, {"error": "unauthorized"})
                    return
                if self.path != "/tasks":
                    self._send_json(404, {"error": "not_found"})
                    return
                try:
                    body = self._read_json()
                    if set(body) - {"request_id", "event_id", "payload"}:
                        raise ValueError("Only request_id, event_id, and payload are accepted.")
                    result = service.accept_task(
                        body.get("request_id"), body.get("event_id"), body.get("payload")
                    )
                except ServiceDraining:
                    self._send_json(503, {"error": "service_draining"})
                    return
                except IdempotencyKeyConflict as exc:
                    self._send_json(409, {"error": "idempotency_conflict", "message": str(exc)})
                    return
                except (JournalTransitionConflict, ValueError, TypeError) as exc:
                    self._send_json(400, {"error": "invalid_request", "message": str(exc)})
                    return
                except TaskJournalError:
                    self._send_json(503, {"error": "journal_unavailable"})
                    return
                self._send_json(200 if result.duplicate else 202, {
                    "request_id": result.task.request_id,
                    "event_id": result.task.event_id,
                    "status": result.task.status,
                    "duplicate": result.duplicate,
                })

        return Handler

    def start(self):
        with self._lifecycle_lock:
            return self._start_serialized()

    def _start_serialized(self):
        with self._guard:
            if self._state != "stopped":
                raise TaskServiceError(f"Cannot start service while state is {self._state!r}.")
            self._state = "starting"
        instance_lock = ServiceInstanceLock(self.lock_path, self.lock_timeout_seconds)
        try:
            instance_lock.acquire()
            replay = self.journal.replay()
            if self._integrated:
                self._executor = ThreadPoolExecutor(
                    max_workers=self.max_workers, thread_name_prefix="diagnosis-task"
                )
                self.start_recovery()
            server = _LoopbackHTTPServer((self.HOST, self.port), self._make_handler())
            if server.server_address[0] != self.HOST:
                server.server_close()
                raise TaskServiceError("The HTTP server did not bind to the required loopback address.")
            token = secrets.token_urlsafe(32)
            server_thread = threading.Thread(
                target=server.serve_forever,
                name="diagnosis-task-http",
                daemon=False,
            )
            with self._guard:
                self._instance_lock = instance_lock
                self._server = server
                self._server_thread = server_thread
                self._token = token
                self._startup_tasks = dict(replay.tasks)
                self._state = "running"
            server_thread.start()
            if self._integrated:
                self._recovery_stop.clear()
                self._recovery_thread = threading.Thread(
                    target=self._recovery_loop, name="diagnosis-task-recovery", daemon=False
                )
                self._recovery_thread.start()
                for task in self.journal.list_tasks().values():
                    if task.status == "Accepted":
                        self._schedule(task.request_id)
            return self.address
        except Exception:
            try:
                executor, self._executor = self._executor, None
                if executor is not None:
                    executor.shutdown(wait=True, cancel_futures=True)
                instance_lock.release()
            finally:
                with self._guard:
                    server = self._server
                    self._server = None
                    self._server_thread = None
                    self._instance_lock = None
                    self._token = None
                    self._state = "stopped"
                if server is not None:
                    server.server_close()
            raise

    def accept_task(self, request_id, event_id, payload=None):
        """Admit one task before draining, then persist it outside the state lock."""
        with self._condition:
            if self._state != "running":
                raise ServiceDraining("The Task Service is not accepting new tasks.")
            self._inflight_accepts += 1
        try:
            result = self.journal.accept(request_id, event_id, payload)
            # A duplicate request can observe a task already Running. Only
            # Accepted work is eligible for first dispatch; scheduling Running
            # again can invoke the Agent twice when CandidateReady is absent.
            if (result.task.status == "Accepted"
                    and self._integrated and self._executor is not None):
                self._schedule(request_id)
            return result
        finally:
            with self._condition:
                self._inflight_accepts -= 1
                if self._inflight_accepts == 0:
                    self._condition.notify_all()

    @property
    def _integrated(self):
        return self.repository is not None and self.candidate_store is not None

    def _now(self):
        value = self._clock()
        if value.tzinfo is None or value.utcoffset() != timedelta(0):
            raise ValueError("Task Service clock must return a timezone-aware UTC datetime.")
        return value.astimezone(timezone.utc)

    @staticmethod
    def _time_text(value):
        return value.astimezone(timezone.utc).isoformat(timespec="microseconds").replace("+00:00", "Z")

    @staticmethod
    def _same_utc_time(left, right):
        try:
            left_value = datetime.fromisoformat(left.replace("Z", "+00:00")) if isinstance(left, str) else left
            right_value = datetime.fromisoformat(right.replace("Z", "+00:00")) if isinstance(right, str) else right
            return left_value.astimezone(timezone.utc) == right_value.astimezone(timezone.utc)
        except (AttributeError, TypeError, ValueError):
            return False

    def _request_guard(self, request_id):
        with self._request_guards_guard:
            return self._request_guards.setdefault(request_id, threading.RLock())

    def _source_transition(self, request_id, event_types):
        for record in reversed(self.journal.get_events(request_id)):
            if record.event_type in event_types:
                return record
        return None

    def _append(self, event_type, request_id, event_id, payload, operation_key):
        payload = dict(payload or {})
        ack_sources = {
            "Claimed": {"ClaimIntent"},
            "Renewed": {"RenewIntent"},
            "Recovered": {"RecoveryIntent"},
            "CommitConfirmed": {"CommitIntent"},
            "Failed": {"FailureIntent", "RecoveryIntent"},
            "ProjectionConfirmed": {"CommitConfirmed"},
        }
        if event_type in ack_sources and not payload.get("source_intent_id"):
            source = self._source_transition(request_id, ack_sources[event_type])
            if source is None:
                raise TaskServiceError(f"{event_type} has no durable source intent.")
            payload["source_intent_id"] = source.transition_id
        if event_type in {"ClosedConflict", "Superseded"} and not payload.get("source_intent_id"):
            source = self._source_transition(request_id, {
                "ClaimIntent", "RenewIntent", "CandidateReady", "CommitIntent",
                "FailureIntent", "RecoveryIntent", "Claimed", "Renewed", "Recovered",
            })
            if source is None:
                raise TaskServiceError(f"{event_type} has no durable pending source intent.")
            payload["source_intent_id"] = source.transition_id
        transition_id = str(uuid.uuid5(
            uuid.NAMESPACE_URL,
            f"ai-iot-task:{request_id}:{event_type}:{operation_key}",
        ))
        result = self.journal.append_transition(
            event_type, request_id=request_id, event_id=event_id,
            transition_id=transition_id, payload=payload,
        )
        if event_type in {"Failed", "ClosedConflict", "Superseded", "CommitConfirmed", "ProjectionConfirmed"}:
            with self._guard:
                self._runtime_errors.pop(request_id, None)
        return result

    def _event(self, event_id):
        event = self.repository.find_anomaly_event(event_id)
        if event is None:
            return None
        return event

    def _schedule(self, request_id):
        if not self._integrated or self._executor is None:
            return False
        with self._scheduled_guard:
            if request_id in self._scheduled:
                return False
            self._scheduled.add(request_id)
        try:
            self._executor.submit(self._run_request, request_id)
            return True
        except Exception:
            with self._scheduled_guard:
                self._scheduled.discard(request_id)
            raise

    def submit(self, event_id, *, request_id=None, payload=None):
        """Durably accept and schedule a new diagnosis request."""
        request_id = request_id or str(uuid.uuid4())
        payload = {} if payload is None else dict(payload)
        payload["retry"] = False
        return self.accept_task(request_id, event_id, payload)

    def retry(self, event_id, *, request_id=None, payload=None):
        """Accept an explicit retry; Repository enforces Failed + new request ID."""
        request_id = request_id or str(uuid.uuid4())
        payload = {} if payload is None else dict(payload)
        payload["retry"] = True
        return self.accept_task(request_id, event_id, payload)

    def get_status(self, request_id):
        """Read the durable Journal snapshot for one request without side effects."""
        return self.journal.get_task(request_id)

    def claim(self, request_id):
        with self._request_guard(request_id):
            return self._claim_locked(request_id)

    def _claim_locked(self, request_id):
        task = self.journal.get_task(request_id)
        if task is None:
            raise TaskServiceError("Task request was not found in the Journal.")
        if task.status != "Accepted":
            return task
        event = self._event(task.event_id)
        if event is None:
            now = self._now()
            self._append("ClaimIntent", request_id, task.event_id, {
                "expected_revision": None, "worker_id": self.worker_id,
                "now": self._time_text(now),
                "lease_until": self._time_text(now + timedelta(seconds=self.lease_seconds)),
                "retry": bool(task.payload.get("retry", False)),
            }, f"claim-missing-event:{self.worker_id}")
            return self._terminal_rejection(task, "event_not_found", None)
        now = self._now()
        lease_until = now + timedelta(seconds=self.lease_seconds)
        retry = bool(task.payload.get("retry", False))
        claim_worker_id = f"{self.worker_id}/claim/{request_id}"
        intent = {
            "expected_revision": event.revision,
            "worker_id": claim_worker_id,
            "now": self._time_text(now),
            "lease_until": self._time_text(lease_until),
            "retry": retry,
        }
        self._append("ClaimIntent", request_id, task.event_id, intent,
                     f"claim:{event.revision}:{self.worker_id}")
        result = self.repository.claim_diagnosis(
            task.event_id, expected_revision=event.revision,
            request_id=request_id, worker_id=claim_worker_id, now=self._now,
            lease_until=lease_until, retry=retry,
        )
        if result.status != "claimed":
            return self._terminal_rejection(task, self._claim_reason(result.status), result)
        claimed = result.event
        ack = {
            **intent,
            "claim_token": claimed.diagnosis_claim_token,
            "projected_revision": claimed.revision,
            "attempts": claimed.diagnosis_attempts,
        }
        # Agent execution is impossible until this durable acknowledgement returns.
        self._append("Claimed", request_id, task.event_id, ack,
                     f"claimed:{claimed.diagnosis_claim_token}:{claimed.revision}")
        return self.journal.get_task(request_id)

    @staticmethod
    def _claim_reason(status):
        return {
            "closed": "event_closed", "attempt_limit": "attempt_limit",
            "revision_conflict": "revision_conflict", "already_running": "already_running",
            "already_claimed": "already_claimed", "retry_required": "retry_required",
            "request_reuse": "request_reuse", "invalid_state": "invalid_state",
            "not_found": "event_not_found", "lease_expired": "lease_expired",
        }.get(status, status)

    def _terminal_rejection(self, task, reason, result):
        closed = reason in {"event_closed", "closed"}
        event_type = "ClosedConflict" if closed else "Superseded"
        current = None if result is None else result.event
        payload = {
            "reason_code": reason,
            "current_revision": None if result is None else result.current_revision,
            "current_request_id": None if current is None else current.diagnosis_request_id,
            "current_claim_token": None if current is None else current.diagnosis_claim_token,
        }
        self._append(event_type, task.request_id, task.event_id, payload,
                     f"rejected:{event_type}:{reason}:{payload['current_revision']}")
        return self.journal.get_task(task.request_id)

    def renew(self, request_id, claim_token):
        task = self.journal.get_task(request_id)
        if task is None:
            raise TaskServiceError("Task request was not found in the Journal.")
        with self._request_guard(request_id):
            event = self._event(task.event_id)
            if event is None:
                raise TaskServiceError("Event disappeared while renewing its lease.")
            if task.status in {"Success", "ProjectionConfirmed", "Failed", "ClosedConflict", "Superseded"}:
                raise TaskServiceError("Lease renewal is rejected for a terminal task.")
            if event.process_status == "Closed":
                return self._terminal_rejection(task, "event_closed", None)
            if task.status == "CandidateReady":
                raise TaskServiceError("Lease renewal is forbidden after durable CandidateReady.")
            now = self._now()
            lease_until = now + timedelta(seconds=self.lease_seconds)
            payload = {
                "claim_token": claim_token, "worker_id": event.diagnosis_worker_id,
                "expected_revision": event.revision, "now": self._time_text(now),
                "lease_until": self._time_text(lease_until),
                "projected_revision": event.revision + 1,
            }
            self._append("RenewIntent", request_id, task.event_id, payload,
                         f"renew-intent:{claim_token}:{event.revision}")
            result = self.repository.renew_diagnosis_lease(
                task.event_id, expected_revision=event.revision, request_id=request_id,
                claim_token=claim_token, worker_id=event.diagnosis_worker_id,
                now=self._now, lease_until=lease_until,
            )
            if result.status != "renewed":
                return self._terminal_rejection(task, self._claim_reason(result.status), result)
            self._append("Renewed", request_id, task.event_id, payload,
                         f"renewed:{claim_token}:{result.current_revision}")
            return self.journal.get_task(request_id)

    def _candidate_record(self, request_id):
        records = self.journal.get_events(request_id)
        for record in reversed(records):
            if record.event_type == "CandidateReady":
                return record
        return None

    def _read_candidate(self, task, candidate_record):
        payload = candidate_record.payload
        return self.candidate_store.read(
            payload["candidate_ref"], expected_sha256=payload["candidate_sha256"],
            expected_request_id=task.request_id, expected_event_id=task.event_id,
            expected_producer_claim_token=payload["producer_claim_token"],
        )

    def commit(self, request_id, claim_token, candidate_ref=None, candidate_sha256=None):
        task = self.journal.get_task(request_id)
        if task is None:
            raise TaskServiceError("Task request was not found in the Journal.")
        if task.status in {"Failed", "ClosedConflict", "Superseded"}:
            raise TaskServiceError("Commit is rejected for a terminal task.")
        if task.status in {"Success", "ProjectionConfirmed"}:
            terminal_event = self._event(task.event_id)
            if (terminal_event is not None and terminal_event.diagnosis_status == "Success"
                    and terminal_event.diagnosis_request_id == request_id
                    and terminal_event.diagnosis_claim_token == claim_token):
                return task
            raise TaskServiceError("Commit rejected by the current request/token fencing state.")
        if task.status == "CommitPending":
            current = self._event(task.event_id)
            if current is not None and current.diagnosis_status == "Success":
                return self.reconcile(request_id)
        with self._request_guard(request_id):
            task = self.journal.get_task(request_id)
            if task is None or task.status in {"Success", "ProjectionConfirmed"}:
                if task is None:
                    return None
                current = self._event(task.event_id)
                if (current is not None and current.diagnosis_status == "Success"
                        and current.diagnosis_request_id == request_id
                        and current.diagnosis_claim_token == claim_token):
                    return task
                raise TaskServiceError("Commit rejected by the current request/token fencing state.")
            if task.status == "CommitPending":
                current = self._event(task.event_id)
                if current is not None and current.diagnosis_status == "Success":
                    return self._reconcile_locked(request_id)
            candidate_record = self._candidate_record(request_id)
            if candidate_record is None:
                raise TaskServiceError("Commit is not allowed before durable CandidateReady.")
            candidate = self._read_candidate(task, candidate_record)
            if candidate_ref is not None and candidate_ref != candidate.candidate_ref:
                raise CandidateIntegrityError("Requested candidate_ref does not match CandidateReady.")
            if candidate_sha256 is not None and candidate_sha256 != candidate.candidate_sha256:
                raise CandidateIntegrityError("Requested candidate hash does not match CandidateReady.")
            event = self._event(task.event_id)
            if event is None:
                raise TaskServiceError("Event disappeared before diagnosis commit.")
            if event.process_status == "Closed":
                return self._terminal_rejection(task, "event_closed", None)
            if event.diagnosis_claim_token != claim_token:
                raise TaskServiceError("Commit rejected by the current request/token fencing state.")
            report_ref = self.candidate_store.report_reference(
                request_id, candidate.candidate_sha256
            )
            now = self._now()
            payload = {
                "request_id": request_id, "event_id": task.event_id,
                "producer_claim_token": candidate.envelope["producer_claim_token"],
                "commit_claim_token": claim_token,
                "worker_id": event.diagnosis_worker_id,
                "candidate_ref": candidate.candidate_ref,
                "candidate_sha256": candidate.candidate_sha256,
                "report_ref": report_ref,
                "expected_revision": event.revision,
                "projected_revision": event.revision + 1,
                "diagnosis_sha256": hashlib.sha256(json.dumps(
                    candidate.envelope["structured_diagnosis"], ensure_ascii=False,
                    sort_keys=True, separators=(",", ":")
                ).encode("utf-8")).hexdigest(),
                "now": self._time_text(now),
            }
            prior_intent = next((record for record in reversed(self.journal.get_events(request_id))
                                 if record.event_type == "CommitIntent"), None)
            if prior_intent is not None:
                prior = prior_intent.payload
                for key in ("request_id", "event_id", "producer_claim_token", "candidate_ref",
                            "candidate_sha256", "report_ref"):
                    if prior.get(key) != payload.get(key):
                        raise TaskServiceError("Existing CommitIntent does not match the durable candidate.")
                if (prior.get("commit_claim_token") == claim_token
                        and prior.get("expected_revision") == event.revision):
                    payload = prior
                    intent = type("IntentRef", (), {"record": prior_intent})()
                else:
                    intent = self._append("CommitIntent", request_id, task.event_id, payload,
                                          f"commit-intent:{claim_token}:{event.revision}:{candidate.candidate_sha256}")
            else:
                intent = self._append("CommitIntent", request_id, task.event_id, payload,
                                      f"commit-intent:{claim_token}:{event.revision}:{candidate.candidate_sha256}")
            # V1.3 requires the content-addressed report to be durable before
            # the CSV can expose its reference. An unreferenced report after a
            # failed CAS is safe and is reused by the same request/hash retry.
            published_report = self.candidate_store.publish_report(candidate)
            if published_report != report_ref:
                raise CandidateIntegrityError(
                    "Published report reference differs from the CommitIntent projection."
                )
            result = self.repository.commit_diagnosis(
                task.event_id, expected_revision=event.revision, request_id=request_id,
                claim_token=claim_token, worker_id=event.diagnosis_worker_id,
                now=self._now, result_fields={"report": report_ref},
            )
            if result.status != "updated":
                if result.status == "closed":
                    return self._terminal_rejection(task, "event_closed", result)
                if result.status == "lease_expired":
                    latest = self._event(task.event_id)
                    if (latest is not None and latest.process_status != "Closed"
                            and latest.diagnosis_status == "Running"
                            and latest.diagnosis_request_id == request_id):
                        new_token = self._adopt_candidate(task, latest, candidate)
                        return self.commit(request_id, new_token,
                                           candidate.candidate_ref, candidate.candidate_sha256)
                return self._terminal_rejection(task, result.status, result)
            confirmed_payload = {**payload, "projected_revision": result.event.revision,
                                 "source_intent_id": intent.record.transition_id}
            self._append("CommitConfirmed", request_id, task.event_id, confirmed_payload,
                         f"commit-confirmed:{claim_token}:{result.event.revision}:{candidate.candidate_sha256}")
            self._publish_projection(task, candidate)
            return self.journal.get_task(request_id)

    def _publish_projection(self, task, candidate):
        diagnosis = candidate.envelope["structured_diagnosis"]
        commit_ack = next((record for record in reversed(self.journal.get_events(task.request_id))
                           if record.event_type == "CommitConfirmed"), None)
        if commit_ack is None:
            raise TaskServiceError("Projection publication requires durable CommitConfirmed.")
        expected_report = self.candidate_store.report_reference(
            task.request_id, candidate.candidate_sha256
        )
        published_report = self.candidate_store.publish_report(candidate)
        if published_report != expected_report:
            raise CandidateIntegrityError("Published report reference differs from the committed projection.")
        self.diagnosis_publisher(
            task.event_id, task.request_id, candidate.candidate_sha256, diagnosis
        )
        self._append("ProjectionConfirmed", task.request_id, task.event_id, {
            "candidate_ref": candidate.candidate_ref,
            "candidate_sha256": candidate.candidate_sha256,
            "report_ref": expected_report,
            "worker_id": commit_ack.payload.get("worker_id"),
            "producer_claim_token": commit_ack.payload.get("producer_claim_token"),
            "commit_claim_token": commit_ack.payload.get("commit_claim_token"),
            "diagnosis_sha256": commit_ack.payload.get("diagnosis_sha256"),
            "request_id": task.request_id,
            "event_id": task.event_id,
            "expected_revision": commit_ack.payload["projected_revision"] - 1,
            "projected_revision": commit_ack.payload["projected_revision"],
        }, f"projection-confirmed:{candidate.candidate_sha256}")

    def fail(self, request_id, claim_token, error_code, error_message):
        task = self.journal.get_task(request_id)
        if task is None:
            raise TaskServiceError("Task request was not found in the Journal.")
        with self._request_guard(request_id):
            event = self._event(task.event_id)
            if event is None:
                raise TaskServiceError("Event disappeared before failure projection.")
            if task.status in {"Success", "ProjectionConfirmed", "Failed", "ClosedConflict", "Superseded"}:
                raise TaskServiceError("Failure projection is rejected for a terminal task.")
            if event.process_status == "Closed":
                return self._terminal_rejection(task, "event_closed", None)
            now = self._now()
            payload = {
                "claim_token": claim_token, "worker_id": event.diagnosis_worker_id,
                "expected_revision": event.revision, "projected_revision": event.revision + 1,
                "error_code": str(error_code), "error_message": str(error_message),
                "now": self._time_text(now),
            }
            if str(error_code) == "CandidateIntegrityFailure":
                candidate_record = self._candidate_record(request_id)
                if candidate_record is not None:
                    payload.update({
                        "candidate_ref": candidate_record.payload.get("candidate_ref"),
                        "candidate_sha256": candidate_record.payload.get("candidate_sha256"),
                        "producer_claim_token": candidate_record.payload.get("producer_claim_token"),
                    })
            prior_intent = next((record for record in reversed(self.journal.get_events(request_id))
                                 if record.event_type == "FailureIntent"), None)
            if prior_intent is not None and prior_intent.payload.get("expected_revision") == event.revision:
                prior = prior_intent.payload
                if any(prior.get(key) != payload.get(key) for key in (
                    "claim_token", "worker_id", "error_code", "error_message"
                )):
                    raise TaskServiceError("Existing FailureIntent differs from this failure request.")
                payload = prior_intent.payload
                intent = type("IntentRef", (), {"record": prior_intent})()
            else:
                intent = self._append("FailureIntent", request_id, task.event_id, payload,
                                      f"failure-intent:{claim_token}:{event.revision}:{error_code}")
            result = self.repository.fail_diagnosis(
                task.event_id, expected_revision=event.revision, request_id=request_id,
                claim_token=claim_token, worker_id=event.diagnosis_worker_id,
                now=self._now, error_code=str(error_code), error_message=str(error_message),
            )
            if result.status != "updated":
                if result.status == "closed":
                    return self._terminal_rejection(task, "event_closed", result)
                if result.status == "lease_expired":
                    recovery_payload = {
                        "request_id": request_id, "event_id": task.event_id,
                        "expected_revision": event.revision,
                        "claim_token": claim_token,
                        "worker_id": event.diagnosis_worker_id,
                        "reason": f"Interrupted: FailureIntent reached after lease expiry ({error_code}).",
                        "now": self._time_text(now),
                        "projected_revision": event.revision + 1,
                        "recovery_kind": "no_candidate_interruption",
                        "recovery_round_id": str(uuid.uuid5(
                            uuid.NAMESPACE_URL,
                            f"no-candidate:{request_id}:{intent.record.transition_id}:"
                            f"{claim_token}:{event.revision}:{event.diagnosis_worker_id}:"
                            f"{event.diagnosis_lease_until}",
                        )),
                        "attempt_seq": 1,
                        "previous_transition_id": None,
                        "supersedes_intent_id": None,
                        "source_intent_id": intent.record.transition_id,
                    }
                    recovery_intent = self._append(
                        "RecoveryIntent", request_id, task.event_id, recovery_payload,
                        f"failure-expired-recovery:{claim_token}:{event.revision}",
                    )
                    recovered = self.repository.recover_expired_diagnosis(
                        task.event_id, expected_revision=event.revision,
                        request_id=request_id, claim_token=claim_token,
                        now=self._now, reason=recovery_payload["reason"],
                    )
                    if recovered.status == "updated":
                        self._append("Failed", request_id, task.event_id,
                                     {**recovery_payload,
                                      "source_intent_id": recovery_intent.record.transition_id,
                                      "projected_revision": recovered.event.revision,
                                      "error_code": "Interrupted"},
                                     f"recovery-failed:{claim_token}:{recovered.event.revision}")
                        return self.journal.get_task(request_id)
                    if recovered.status == "closed":
                        return self._terminal_rejection(task, "event_closed", recovered)
                    if recovered.status == "lease_active":
                        return self.journal.get_task(request_id)
                    raise TaskServiceError(f"Expired failure recovery rejected: {recovered.status}")
                return self._terminal_rejection(task, result.status, result)
            self._append("Failed", request_id, task.event_id,
                         {**payload, "projected_revision": result.event.revision,
                          "source_intent_id": intent.record.transition_id},
                         f"failed:{claim_token}:{result.event.revision}:{error_code}")
            return self.journal.get_task(request_id)

    def _run_request(self, request_id):
        try:
            task = self.journal.get_task(request_id)
            if task is None:
                return
            if task.status == "Accepted":
                task = self.claim(request_id)
            if task is None or task.status in {"ClosedConflict", "Superseded", "Failed"}:
                return
            candidate_record = self._candidate_record(request_id)
            if candidate_record is None:
                event = self._event(task.event_id)
                if event is not None and event.diagnosis_status == "Running":
                    recovered_candidate = self.candidate_store.find_request_candidate(
                        request_id, event.diagnosis_claim_token
                    )
                    if recovered_candidate is not None:
                        self._append("CandidateReady", request_id, task.event_id, {
                            "candidate_ref": recovered_candidate.candidate_ref,
                            "candidate_sha256": recovered_candidate.candidate_sha256,
                            "request_id": request_id, "event_id": task.event_id,
                            "producer_claim_token": event.diagnosis_claim_token,
                        }, f"candidate-ready:{event.diagnosis_claim_token}:{recovered_candidate.candidate_sha256}")
                        candidate_record = self._candidate_record(request_id)
            if candidate_record is not None:
                task = self.journal.get_task(request_id)
                event = self._event(task.event_id)
                if event is None:
                    return
                claim_token = candidate_record.payload.get("commit_claim_token") or event.diagnosis_claim_token
                if event.process_status == "Closed":
                    self._terminal_rejection(task, "event_closed", None)
                    return
                candidate = self._read_candidate(task, candidate_record)
                if event.diagnosis_status == "Running" and event.diagnosis_lease_until:
                    lease = datetime.fromisoformat(event.diagnosis_lease_until.replace("Z", "+00:00"))
                    if self._now() >= lease:
                        claim_token = self._adopt_candidate(task, event, candidate)
                self.commit(request_id, claim_token, candidate.candidate_ref, candidate.candidate_sha256)
                return
            task = self.journal.get_task(request_id)
            if task.status != "Running":
                return
            event = self._event(task.event_id)
            if event is None:
                return
            lease = datetime.fromisoformat(event.diagnosis_lease_until.replace("Z", "+00:00"))
            if event.diagnosis_status != "Running" or self._now() >= lease:
                return
            self._execute_agent(task, event)
        except CandidateIntegrityError as exc:
            self._record_runtime_error(request_id, f"CandidateIntegrityFailure: {exc}")
            task = self.journal.get_task(request_id)
            if task is not None:
                event = self._event(task.event_id)
                try:
                    self._handle_candidate_integrity(task, event, exc)
                except Exception as resolution_exc:
                    self._record_runtime_error(request_id, f"{exc}; candidate isolation/recovery failed: {resolution_exc}")
        except Exception as exc:
            # Durable intent and current CSV are retained for startup reconciliation.
            # HTTP status includes this volatile detail until a durable transition
            # resolves it; the Journal remains the recovery authority.
            self._record_runtime_error(request_id, str(exc))
        finally:
            with self._scheduled_guard:
                self._scheduled.discard(request_id)

    def _record_runtime_error(self, request_id, message):
        with self._guard:
            self._runtime_errors[request_id] = str(message)[:2000]

    def _handle_candidate_integrity(self, task, event, error):
        record = self._candidate_record(task.request_id)
        candidate_ref = None if record is None else record.payload.get("candidate_ref")
        quarantined = self.candidate_store.quarantine(candidate_ref, str(error))
        if event is None:
            raise TaskServiceError("Event is missing while isolating an invalid candidate.")
        if event.process_status == "Closed":
            return self._terminal_rejection(task, "event_closed", None)
        if event.diagnosis_status == "Success":
            self._record_runtime_error(
                task.request_id,
                f"CandidateIntegrityFailure after Success; Event projection preserved; quarantined={quarantined}",
            )
            return task
        if event.diagnosis_status != "Running":
            raise TaskServiceError("Invalid candidate has no active or successful Event projection.")
        return self.fail(
            task.request_id, event.diagnosis_claim_token,
            "CandidateIntegrityFailure", str(error),
        )

    def _agent_call(self, event, task, claim_token):
        agent = self.agent
        if agent is None:
            from ai.diagnosis_agent import diagnose_candidate
            agent = diagnose_candidate
        return agent(event.to_dict(), event_id=task.event_id,
                     request_id=task.request_id, producer_claim_token=claim_token)

    def _execute_agent(self, task, event):
        claim_token = event.diagnosis_claim_token
        stop_renewal = threading.Event()
        lost = threading.Event()
        def keep_lease():
            while not stop_renewal.wait(self.renew_interval_seconds):
                try:
                    self.renew(task.request_id, claim_token)
                except Exception:
                    lost.set()
                    return
        keeper = threading.Thread(target=keep_lease, name=f"lease-{task.request_id}", daemon=True)
        keeper.start()
        try:
            envelope = self._agent_call(event, task, claim_token)
            if lost.is_set():
                return
            stored = self.candidate_store.save(envelope)
            ready = {
                "candidate_ref": stored.candidate_ref,
                "candidate_sha256": stored.candidate_sha256,
                "request_id": task.request_id,
                "event_id": task.event_id,
                "producer_claim_token": claim_token,
            }
            try:
                self._append("CandidateReady", task.request_id, task.event_id, ready,
                             f"candidate-ready:{claim_token}:{stored.candidate_sha256}")
            except Exception:
                # Candidate bytes are durable; recovery will discover and verify
                # this unique request/producer artifact instead of rerunning Agent.
                return
            self.commit(task.request_id, claim_token, stored.candidate_ref, stored.candidate_sha256)
        except Exception as exc:
            if not lost.is_set() and "stored" not in locals():
                try:
                    code = "CandidateIntegrityFailure" if isinstance(exc, (CandidateIntegrityError, CandidateConflict)) else "DiagnosisExecutionFailure"
                    self.fail(task.request_id, claim_token, code, str(exc))
                except Exception as fail_exc:
                    self._record_runtime_error(task.request_id, f"{exc}; FailureIntent processing failed: {fail_exc}")
        finally:
            stop_renewal.set()
            keeper.join()

    def _adopt_candidate(self, task, event, candidate, _retry_depth=0):
        if _retry_depth >= 3:
            raise TaskServiceError("Recovery adoption lease repeatedly expired before its CAS.")
        if event.process_status == "Closed":
            self._terminal_rejection(task, "event_closed", None)
            raise TaskServiceError("Candidate adoption is rejected for a Closed Event.")
        latest = self._event(task.event_id)
        if (latest is None or latest.process_status == "Closed"
                or latest.diagnosis_status != "Running"
                or latest.diagnosis_request_id != task.request_id
                or latest.diagnosis_claim_token != event.diagnosis_claim_token
                or latest.diagnosis_worker_id != event.diagnosis_worker_id
                or latest.revision != event.revision
                or not self._same_utc_time(latest.diagnosis_lease_until, event.diagnosis_lease_until)):
            self._terminal_rejection(task, "recovery_superseded", None)
            raise TaskServiceError("Candidate adoption source claim changed before intent creation.")
        event = latest
        now = self._now()
        records = self.journal.get_events(task.request_id)
        adoption_intents = [record for record in records
                            if record.event_type == "RecoveryIntent"
                            and record.payload.get("recovery_kind") == "candidate_adoption"
                            and record.payload.get("expired_claim_token") == event.diagnosis_claim_token
                            and record.payload.get("expected_revision") == event.revision
                            and record.payload.get("candidate_sha256") == candidate.candidate_sha256]
        prior_intent = adoption_intents[-1] if adoption_intents else None
        if prior_intent is not None:
            prior = prior_intent.payload
            prior_lease = datetime.fromisoformat(prior["lease_until"].replace("Z", "+00:00"))
            if prior_lease > now:
                payload = prior
                intent = prior_intent
            else:
                # The CSV still matches the original claim, proving this CAS did not adopt.
                round_id = prior["recovery_round_id"]
                attempt_seq = prior["attempt_seq"] + 1
                previous_transition_id = prior_intent.transition_id
                source_record = prior_intent
                recovery_worker_id = (
                    f"{self.worker_id}/recovery/{task.request_id}/"
                    f"{event.diagnosis_claim_token}/{event.revision}/{attempt_seq}"
                )
                lease_until = now + timedelta(seconds=self.lease_seconds)
                payload = self._candidate_adoption_payload(
                    task, event, candidate, now, lease_until, recovery_worker_id,
                    round_id, attempt_seq, source_record,
                    previous_transition_id=previous_transition_id,
                )
                intent = self._append(
                    "RecoveryIntent", task.request_id, task.event_id, payload,
                    f"adopt:{round_id}:{attempt_seq}:{event.revision}:"
                    f"{event.diagnosis_claim_token}:{candidate.candidate_sha256}",
                )
        else:
            source_record = next((record for record in reversed(records)
                                  if record.event_type in {
                                      "CommitIntent", "CandidateReady", "Recovered"
                                  }), None)
            if source_record is None:
                raise TaskServiceError("Candidate adoption has no durable CandidateReady/Commit source.")
            round_key = (
                f"candidate-adoption:{task.request_id}:{source_record.transition_id}:"
                f"{event.diagnosis_claim_token}:{event.revision}:{candidate.candidate_sha256}"
            )
            round_id = str(uuid.uuid5(uuid.NAMESPACE_URL, round_key))
            attempt_seq = 1
            recovery_worker_id = (
                f"{self.worker_id}/recovery/{task.request_id}/"
                f"{event.diagnosis_claim_token}/{event.revision}/1"
            )
            lease_until = now + timedelta(seconds=self.lease_seconds)
            payload = self._candidate_adoption_payload(
                task, event, candidate, now, lease_until, recovery_worker_id,
                round_id, attempt_seq, source_record,
            )
            intent = self._append(
                "RecoveryIntent", task.request_id, task.event_id, payload,
                f"adopt:{round_id}:{attempt_seq}:{event.revision}:"
                f"{event.diagnosis_claim_token}:{candidate.candidate_sha256}",
            )

        result = self.repository.adopt_candidate_commit(
            task.event_id, expected_revision=event.revision, request_id=task.request_id,
            expired_claim_token=event.diagnosis_claim_token,
            recovery_worker_id=payload["recovery_worker_id"], now=self._now,
            lease_until=datetime.fromisoformat(payload["lease_until"].replace("Z", "+00:00")),
        )
        if result.status == "invalid_lease":
            current = self._event(task.event_id)
            if (current is not None and current.process_status != "Closed"
                    and current.diagnosis_status == "Running"
                    and current.diagnosis_request_id == task.request_id
                    and current.diagnosis_claim_token == event.diagnosis_claim_token
                    and current.diagnosis_worker_id == event.diagnosis_worker_id
                    and current.revision == event.revision):
                return self._adopt_candidate(task, current, candidate, _retry_depth + 1)
        if result.status == "lease_active":
            raise TaskServiceError("Candidate adoption remains pending until the source lease expires.")
        if result.status != "adopted":
            self._terminal_rejection(task, self._claim_reason(result.status), result)
            raise TaskServiceError(f"Candidate adoption rejected: {result.status}")
        self._append("Recovered", task.request_id, task.event_id,
                     {**payload, "claim_token": result.event.diagnosis_claim_token,
                      "worker_id": payload["recovery_worker_id"],
                      "projected_revision": result.event.revision,
                      "attempts": result.event.diagnosis_attempts,
                      "source_intent_id": getattr(intent, "record", intent).transition_id},
                     f"recovered:{result.event.diagnosis_claim_token}:{result.event.revision}")
        return result.event.diagnosis_claim_token

    def _candidate_adoption_payload(
        self, task, event, candidate, now, lease_until, recovery_worker_id,
        round_id, attempt_seq, source_record, previous_transition_id=None,
    ):
        return {
            "recovery_kind": "candidate_adoption",
            "recovery_round_id": round_id,
            "attempt_seq": attempt_seq,
            "previous_transition_id": previous_transition_id,
            "supersedes_intent_id": previous_transition_id,
            "source_intent_id": source_record.transition_id,
            "expected_revision": event.revision,
            "projected_revision": event.revision + 1,
            "request_id": task.request_id,
            "event_id": task.event_id,
            "expired_claim_token": event.diagnosis_claim_token,
            "producer_claim_token": candidate.envelope["producer_claim_token"],
            "worker_id": event.diagnosis_worker_id,
            "recovery_worker_id": recovery_worker_id,
            "now": self._time_text(now),
            "lease_until": self._time_text(lease_until),
            "candidate_ref": candidate.candidate_ref,
            "candidate_sha256": candidate.candidate_sha256,
            "attempts": event.diagnosis_attempts,
            "intent_created_at_utc": self._time_text(now),
        }

    def reconcile(self, request_id):
        with self._request_guard(request_id):
            return self._reconcile_locked(request_id)

    def _reconcile_locked(self, request_id):
        """Reconcile one durable Journal request with CSV and candidate artifacts."""
        task = self.journal.get_task(request_id)
        if task is None:
            return None
        if not self._integrated:
            return task
        candidate_record = self._candidate_record(request_id)
        event = self._event(task.event_id)
        if event is None:
            if task.status in {"ClaimPending", "Accepted"}:
                return self._terminal_rejection(task, "event_not_found", None)
            raise TaskServiceError("Journal task references a missing Event.")
        if task.status in {"Success", "ProjectionConfirmed"} and candidate_record is None:
            message = "Committed task has no durable CandidateReady record; projection cannot be verified."
            self._record_runtime_error(request_id, message)
            raise TaskServiceError(message)
        if task.status == "CommitPending" and candidate_record is None:
            message = "CommitIntent has no CandidateReady record; refusing unverified recovery."
            self._record_runtime_error(request_id, message)
            raise TaskServiceError(message)
        if event.process_status == "Closed" and task.status not in {
            "Success", "ProjectionConfirmed", "TerminalClosedConflict"
        } and not (event.diagnosis_status == "Success" and candidate_record is not None):
            return self._terminal_rejection(task, "event_closed", None)
        if task.status == "FailurePending":
            return self._reconcile_failure(task, event)
        if task.status == "ClaimPending":
            return self._reconcile_claim(task, event)
        if task.status == "RenewPending":
            return self._reconcile_renew(task, event)
        if task.status == "RecoveryPending":
            recovery_intent = next((record for record in reversed(self.journal.get_events(request_id))
                                    if record.event_type == "RecoveryIntent"), None)
            if recovery_intent is None:
                raise TaskServiceError("RecoveryPending has no RecoveryIntent.")
            rp = recovery_intent.payload
            if rp.get("recovery_kind") == "no_candidate_interruption":
                task = self._resume_no_candidate_recovery(task, event, recovery_intent)
                if task.status in {"RecoveryPending", "Failed", "ClosedConflict", "Superseded"}:
                    return task
            elif rp.get("recovery_kind") == "candidate_adoption":
                if (candidate_record is not None and event.diagnosis_status == "Running"
                        and event.diagnosis_request_id == request_id
                        and event.diagnosis_claim_token == rp.get("expired_claim_token", 0) + 1
                        and event.diagnosis_worker_id == rp.get("recovery_worker_id")
                        and event.revision == rp.get("expected_revision", 0) + 1
                        and self._same_utc_time(event.diagnosis_lease_until, rp.get("lease_until"))):
                    self._append("Recovered", request_id, task.event_id,
                                 {**rp, "claim_token": event.diagnosis_claim_token,
                                  "worker_id": event.diagnosis_worker_id,
                                  "projected_revision": event.revision,
                                  "attempts": event.diagnosis_attempts,
                                  "source_intent_id": recovery_intent.transition_id},
                                 f"recovered:{event.diagnosis_claim_token}:{event.revision}")
                    task = self.journal.get_task(request_id)
                elif (candidate_record is not None and event.diagnosis_status == "Running"
                      and event.diagnosis_request_id == request_id
                      and event.diagnosis_claim_token == rp.get("expired_claim_token")
                      and event.revision == rp.get("expected_revision")
                      and event.diagnosis_worker_id == rp.get("worker_id")):
                    old_lease = datetime.fromisoformat(
                        event.diagnosis_lease_until.replace("Z", "+00:00")
                    )
                    if self._now() < old_lease:
                        return task
                    candidate = self._read_candidate(task, candidate_record)
                    self._adopt_candidate(task, event, candidate)
                    return self._reconcile_locked(request_id)
                else:
                    return self._terminal_rejection(task, "recovery_superseded", None)
            else:
                raise TaskServiceError("RecoveryIntent has an unsupported recovery_kind.")
        if candidate_record is None and event.diagnosis_status == "Running":
            try:
                possible = self.candidate_store.find_request_candidate(
                    request_id, event.diagnosis_claim_token
                )
            except CandidateIntegrityError as exc:
                return self._handle_candidate_integrity(task, event, exc)
            if possible is not None:
                ready = {
                    "candidate_ref": possible.candidate_ref,
                    "candidate_sha256": possible.candidate_sha256,
                    "request_id": request_id, "event_id": task.event_id,
                    "producer_claim_token": event.diagnosis_claim_token,
                }
                self._append("CandidateReady", request_id, task.event_id, ready,
                             f"candidate-ready:{event.diagnosis_claim_token}:{possible.candidate_sha256}")
                task = self.journal.get_task(request_id)
                candidate_record = self._candidate_record(request_id)
        if candidate_record is not None:
            try:
                candidate = self._read_candidate(task, candidate_record)
            except CandidateIntegrityError as exc:
                return self._handle_candidate_integrity(task, event, exc)
            if event.diagnosis_status == "Success":
                commit_intent = next((record for record in reversed(self.journal.get_events(request_id))
                                      if record.event_type == "CommitIntent"), None)
                if commit_intent is None:
                    raise TaskServiceError("CSV Success exists without a durable CommitIntent.")
                cp = commit_intent.payload
                diagnosis_digest = hashlib.sha256(json.dumps(
                    candidate.envelope["structured_diagnosis"], ensure_ascii=False,
                    sort_keys=True, separators=(",", ":")
                ).encode("utf-8")).hexdigest()
                if (event.diagnosis_request_id != request_id
                        or event.diagnosis_claim_token != cp.get("commit_claim_token")
                        or event.diagnosis_worker_id != cp.get("worker_id")
                        or event.report != cp.get("report_ref")
                        or cp.get("producer_claim_token")
                        != candidate.envelope.get("producer_claim_token")
                        or cp.get("report_ref") != self.candidate_store.report_reference(
                            request_id, candidate.candidate_sha256
                        )
                        or cp.get("candidate_ref") != candidate.candidate_ref
                        or cp.get("candidate_sha256") != candidate.candidate_sha256
                        or cp.get("diagnosis_sha256") != diagnosis_digest
                        or cp.get("projected_revision", 0) > event.revision):
                    return self._terminal_rejection(task, "success_projection_mismatch", None)
                # Recovery may find a complete CSV Success projection left by
                # a crash. Re-materialize/verify its exact content-addressed
                # report before acknowledging that projection in the Journal.
                if self.candidate_store.publish_report(candidate) != cp.get("report_ref"):
                    raise CandidateIntegrityError(
                        "Recovered report reference differs from the committed CSV projection."
                    )
                if task.status in {"CommitPending", "Running", "CandidateReady"}:
                    self._append("CommitConfirmed", request_id, task.event_id,
                                 {**cp, "source_intent_id": commit_intent.transition_id},
                                 f"commit-confirmed:{cp['commit_claim_token']}:{cp['projected_revision']}:{candidate.candidate_sha256}")
                    task = self.journal.get_task(request_id)
                if task.status in {"Success", "ProjectionConfirmed"}:
                    self._publish_projection(task, candidate)
                return self.journal.get_task(request_id)
            if event.diagnosis_status == "Running":
                lease = datetime.fromisoformat(event.diagnosis_lease_until.replace("Z", "+00:00"))
                if self._now() >= lease:
                    claim_token = self._adopt_candidate(task, event, candidate)
                    return self.commit(request_id, claim_token, candidate.candidate_ref, candidate.candidate_sha256)
                return self.commit(request_id, event.diagnosis_claim_token,
                                   candidate.candidate_ref, candidate.candidate_sha256)
            if task.status in {"CandidateReady", "CommitPending"}:
                return self._terminal_rejection(task, "claim_fenced", None)
        if event.diagnosis_status == "Running":
            lease = datetime.fromisoformat(event.diagnosis_lease_until.replace("Z", "+00:00"))
            if self._now() >= lease:
                intent = self._create_no_candidate_recovery_intent(task, event)
                return self._resume_no_candidate_recovery(task, event, intent.record)
        if task.status == "Accepted":
            self._schedule(request_id)
        return self.journal.get_task(request_id)

    def _create_no_candidate_recovery_intent(self, task, event, source_record=None):
        if event.process_status == "Closed":
            return self._terminal_rejection(task, "event_closed", None)
        if (event.diagnosis_status != "Running"
                or event.diagnosis_request_id != task.request_id):
            return self._terminal_rejection(task, "recovery_superseded", None)
        candidate_record = self._candidate_record(task.request_id)
        if candidate_record is not None:
            try:
                self._read_candidate(task, candidate_record)
            except CandidateIntegrityError:
                # A broken CandidateReady is not an adoptable candidate; the
                # FailureIntent remains the source of this interruption.
                pass
            else:
                raise TaskServiceError("No-candidate recovery cannot be created for a valid CandidateReady.")
        records = self.journal.get_events(task.request_id)
        prior_no_candidate = next((record for record in reversed(records)
                                   if record.event_type == "RecoveryIntent"
                                   and record.payload.get("recovery_kind") == "no_candidate_interruption"
                                   and record.payload.get("claim_token") == event.diagnosis_claim_token
                                   and record.payload.get("expected_revision") == event.revision), None)
        if prior_no_candidate is not None:
            return prior_no_candidate
        if source_record is None:
            source_record = next((record for record in reversed(records)
                                  if record.event_type in {"FailureIntent", "RenewIntent", "ClaimIntent"}), None)
        if source_record is None:
            raise TaskServiceError("No-candidate RecoveryIntent has no durable source intent.")
        now = self._now()
        round_key = (
            f"no-candidate:{task.request_id}:{source_record.transition_id}:"
            f"{event.diagnosis_claim_token}:{event.diagnosis_worker_id}:"
            f"{event.revision}:{event.diagnosis_lease_until}"
        )
        recovery_round_id = str(uuid.uuid5(uuid.NAMESPACE_URL, round_key))
        reason = "Interrupted: diagnosis lease expired without durable CandidateReady."
        payload = {
            "recovery_kind": "no_candidate_interruption",
            "recovery_round_id": recovery_round_id,
            "attempt_seq": 1,
            "previous_transition_id": None,
            "supersedes_intent_id": None,
            "source_intent_id": source_record.transition_id,
            "request_id": task.request_id,
            "event_id": task.event_id,
            "claim_token": event.diagnosis_claim_token,
            "worker_id": event.diagnosis_worker_id,
            "expected_revision": event.revision,
            "projected_revision": event.revision + 1,
            "lease_until": event.diagnosis_lease_until,
            "reason": reason,
            "intent_created_at_utc": self._time_text(now),
        }
        for key in ("candidate_ref", "candidate_sha256", "producer_claim_token"):
            if key in source_record.payload:
                payload[key] = source_record.payload[key]
        return self._append(
            "RecoveryIntent", task.request_id, task.event_id, payload,
            f"no-candidate:{recovery_round_id}:1",
        )

    def _resume_no_candidate_recovery(self, task, event, intent):
        payload = intent.payload
        if payload.get("recovery_kind") != "no_candidate_interruption":
            raise TaskServiceError("RecoveryIntent is not a no-candidate interruption.")
        if event.process_status == "Closed":
            return self._terminal_rejection(task, "event_closed", None)
        if (event.diagnosis_status == "Failed"
                and event.diagnosis_request_id == task.request_id
                and event.diagnosis_claim_token == payload.get("claim_token")
                and event.diagnosis_error == payload.get("reason")
                and not event.diagnosis_worker_id and not event.diagnosis_lease_until
                and event.revision == payload.get("projected_revision")):
            self._append("Failed", task.request_id, task.event_id,
                         {**payload, "source_intent_id": intent.transition_id,
                          "projected_revision": event.revision,
                          "error_code": "Interrupted"},
                         f"recovery-failed:{payload['claim_token']}:{event.revision}")
            return self.journal.get_task(task.request_id)
        if (event.diagnosis_status != "Running"
                or event.diagnosis_request_id != task.request_id
                or event.diagnosis_claim_token != payload.get("claim_token")
                or event.diagnosis_worker_id != payload.get("worker_id")
                or event.revision != payload.get("expected_revision")
                or not self._same_utc_time(event.diagnosis_lease_until, payload.get("lease_until"))):
            return self._terminal_rejection(task, "recovery_superseded", None)
        result = self.repository.recover_expired_diagnosis(
            task.event_id, expected_revision=payload["expected_revision"],
            request_id=task.request_id, claim_token=payload["claim_token"],
            now=self._now, reason=payload["reason"],
        )
        if result.status == "updated":
            self._append("Failed", task.request_id, task.event_id,
                         {**payload, "source_intent_id": intent.transition_id,
                          "projected_revision": result.event.revision,
                          "error_code": "Interrupted"},
                         f"recovery-failed:{payload['claim_token']}:{result.event.revision}")
            return self.journal.get_task(task.request_id)
        if result.status == "closed":
            return self._terminal_rejection(task, "event_closed", result)
        if result.status in {"lease_active", "revision_conflict", "stale_claim"}:
            if result.status == "lease_active":
                return self.journal.get_task(task.request_id)
            return self._terminal_rejection(task, result.status, result)
        raise TaskServiceError(f"No-candidate interrupted recovery rejected: {result.status}")

    def _reconcile_claim(self, task, event):
        intent = next((record for record in reversed(self.journal.get_events(task.request_id))
                       if record.event_type == "ClaimIntent"), None)
        if intent is None:
            raise TaskServiceError("ClaimPending has no ClaimIntent.")
        p = intent.payload
        if event.diagnosis_status == "Running" and event.diagnosis_request_id == task.request_id:
            lease = datetime.fromisoformat(event.diagnosis_lease_until.replace("Z", "+00:00"))
            if (event.diagnosis_worker_id == p["worker_id"]
                    and self._same_utc_time(event.diagnosis_lease_until, p["lease_until"])
                    and event.revision == p["expected_revision"] + 1):
                self._append("Claimed", task.request_id, task.event_id,
                             {**p, "claim_token": event.diagnosis_claim_token,
                              "projected_revision": event.revision,
                              "attempts": event.diagnosis_attempts},
                             f"claimed:{event.diagnosis_claim_token}:{event.revision}")
                return self.journal.get_task(task.request_id)
            if self._now() >= lease:
                return self._terminal_rejection(task, "lease_expired", None)
        if event.revision == p["expected_revision"]:
            now = self._now()
            lease_until = datetime.fromisoformat(p["lease_until"].replace("Z", "+00:00"))
            if lease_until > now:
                result = self.repository.claim_diagnosis(
                    task.event_id, expected_revision=event.revision,
                    request_id=task.request_id, worker_id=p["worker_id"], now=self._now,
                    lease_until=lease_until, retry=bool(p.get("retry", False)),
                )
                if result.status == "claimed":
                    claimed = result.event
                    self._append("Claimed", task.request_id, task.event_id,
                                 {**p, "claim_token": claimed.diagnosis_claim_token,
                                  "projected_revision": claimed.revision,
                                  "attempts": claimed.diagnosis_attempts},
                                 f"claimed:{claimed.diagnosis_claim_token}:{claimed.revision}")
                    return self.journal.get_task(task.request_id)
        return self._terminal_rejection(task, "claim_superseded", None)

    def _reconcile_renew(self, task, event):
        intent = next((record for record in reversed(self.journal.get_events(task.request_id))
                       if record.event_type == "RenewIntent"), None)
        if intent is None:
            raise TaskServiceError("RenewPending has no RenewIntent.")
        p = intent.payload
        if (event.diagnosis_status == "Running" and event.diagnosis_request_id == task.request_id
                and event.diagnosis_claim_token == p["claim_token"]
                and event.diagnosis_worker_id == p["worker_id"]
                and self._same_utc_time(event.diagnosis_lease_until, p["lease_until"])
                and event.revision == p["projected_revision"]):
            self._append("Renewed", task.request_id, task.event_id, p,
                         f"renewed:{p['claim_token']}:{event.revision}")
            return self.journal.get_task(task.request_id)
        if event.revision == p["expected_revision"] and event.diagnosis_request_id == task.request_id:
            now = self._now()
            lease_until = datetime.fromisoformat(p["lease_until"].replace("Z", "+00:00"))
            if lease_until > now:
                result = self.repository.renew_diagnosis_lease(
                    task.event_id, expected_revision=event.revision,
                    request_id=task.request_id, claim_token=p["claim_token"],
                    worker_id=p["worker_id"], now=self._now, lease_until=lease_until,
                )
                if result.status == "renewed":
                    self._append("Renewed", task.request_id, task.event_id, p,
                                 f"renewed:{p['claim_token']}:{result.event.revision}")
                    return self.journal.get_task(task.request_id)
        return self._terminal_rejection(task, "renew_superseded", None)

    def _reconcile_failure(self, task, event):
        intent = next((record for record in reversed(self.journal.get_events(task.request_id))
                       if record.event_type == "FailureIntent"), None)
        if intent is None:
            raise TaskServiceError("FailurePending has no FailureIntent.")
        p = intent.payload
        if event.process_status == "Closed":
            return self._terminal_rejection(task, "event_closed", None)
        expected_error = f"{p['error_code']}: {p['error_message']}"
        if (event.diagnosis_status == "Failed"
                and event.diagnosis_request_id == task.request_id
                and event.diagnosis_claim_token == p["claim_token"]
                and event.diagnosis_error == expected_error
                and not event.diagnosis_worker_id and not event.diagnosis_lease_until
                and event.revision == p["projected_revision"]):
            self._append("Failed", task.request_id, task.event_id,
                         {**p, "source_intent_id": intent.transition_id,
                          "projected_revision": event.revision},
                         f"failed:{p['claim_token']}:{event.revision}:{p['error_code']}")
            return self.journal.get_task(task.request_id)
        if (event.diagnosis_status == "Running" and event.diagnosis_request_id == task.request_id
                and event.diagnosis_claim_token == p["claim_token"]
                and event.diagnosis_worker_id == p["worker_id"]
                and event.revision == p["expected_revision"]):
            result = self.repository.fail_diagnosis(
                task.event_id, expected_revision=p["expected_revision"],
                request_id=task.request_id, claim_token=p["claim_token"],
                worker_id=p["worker_id"], now=self._now,
                error_code=p["error_code"], error_message=p["error_message"],
            )
            if result.status == "updated":
                self._append("Failed", task.request_id, task.event_id,
                             {**p, "source_intent_id": intent.transition_id,
                              "projected_revision": result.event.revision},
                             f"failed:{p['claim_token']}:{result.event.revision}:{p['error_code']}")
                return self.journal.get_task(task.request_id)
            if result.status == "lease_expired":
                recovery_result = self._create_no_candidate_recovery_intent(
                    task, event, source_record=intent
                )
                recovery_task = self.journal.get_task(task.request_id)
                return self._resume_no_candidate_recovery(
                    recovery_task, event, recovery_result.record
                )
            if result.status == "closed":
                return self._terminal_rejection(task, "event_closed", result)
            return self._terminal_rejection(task, result.status, result)
        return self._terminal_rejection(task, "failure_projection_superseded", None)

    def start_recovery(self):
        with self._recovery_guard:
            return self._start_recovery_locked()

    def _start_recovery_locked(self):
        """Replay Journal first, reconcile durable partial work, then schedule Accepted tasks."""
        if not self._integrated:
            return self.journal.replay()
        replay = self.journal.replay()
        # Keep per-record filesystem locks disjoint: every Journal call returns
        # before a Repository call begins, and vice versa.
        for task in tuple(replay.tasks.values()):
            was_claim_pending = task.status == "ClaimPending"
            if task.status in {"Accepted", "Running", "ClaimPending", "RenewPending", "RecoveryPending",
                               "CandidateReady", "CommitPending", "FailurePending",
                               "Success", "ProjectionConfirmed"}:
                reconciled = self.reconcile(task.request_id)
                # A durable ClaimIntent with a matching CSV claim but a missing
                # Claimed ack proves the Agent was never eligible to start.
                # Once the ack is fsynced, dispatch this first execution once.
                if (was_claim_pending and reconciled is not None
                        and reconciled.status == "Running"
                        and self._candidate_record(task.request_id) is None):
                    self._schedule(task.request_id)
        latest = self.journal.list_tasks()
        self._startup_tasks = dict(latest)
        if self._executor is not None:
            for task in latest.values():
                if task.status == "Accepted":
                    self._schedule(task.request_id)
        return self.journal.replay()

    def _recovery_loop(self):
        while not self._recovery_stop.wait(self._recovery_interval_seconds):
            try:
                self.start_recovery()
            except Exception:
                # Pending durable intents remain in Journal for the next pass;
                # health/status surfaces the task as pending instead of dropping it.
                continue

    def stop_accepting_new_tasks(self):
        with self._lifecycle_lock:
            return self._mark_draining_and_wait()

    def _mark_draining_and_wait(self):
        with self._condition:
            if self._state == "running":
                self._state = "draining"
            elif self._state != "draining":
                return False
            while self._inflight_accepts:
                self._condition.wait()
            return True

    def begin_draining(self):
        return self.stop_accepting_new_tasks()

    def stop(self):
        with self._lifecycle_lock:
            return self._stop_serialized()

    def _stop_serialized(self):
        with self._guard:
            if self._state == "stopped":
                return
        self._mark_draining_and_wait()
        with self._guard:
            server = self._server
            thread = self._server_thread
        if server is not None and thread is not None and thread.is_alive():
            server.shutdown()
            thread.join()
        if server is not None:
            server.server_close()
        self._recovery_stop.set()
        recovery_thread, self._recovery_thread = self._recovery_thread, None
        if recovery_thread is not None and recovery_thread.is_alive():
            recovery_thread.join()
        executor, self._executor = self._executor, None
        if executor is not None:
            executor.shutdown(wait=True, cancel_futures=False)
        with self._guard:
            instance_lock, self._instance_lock = self._instance_lock, None
            self._server = None
            self._server_thread = None
            self._token = None
            self._state = "stopped"
        if instance_lock is not None:
            instance_lock.release()

    close = stop


class TaskServiceClient:
    """Small standard-library client used by infrastructure tests and callers."""

    def __init__(self, address, timeout_seconds=5.0):
        if not isinstance(address, TaskServiceAddress):
            raise TypeError("address must be a TaskServiceAddress.")
        if address.host != DiagnosisTaskService.HOST:
            raise ValueError("Task Service client only accepts the loopback host.")
        self.address = address
        self.timeout_seconds = float(timeout_seconds)

    def _request(self, method, path, payload=None):
        data = None if payload is None else json.dumps(payload).encode("utf-8")
        request = Request(
            self.address.base_url + path,
            data=data,
            headers={"Authorization": "Bearer " + self.address.token,
                     "Content-Type": "application/json"},
            method=method,
        )
        try:
            with urlopen(request, timeout=self.timeout_seconds) as response:
                return response.status, json.loads(response.read().decode("utf-8"))
        except HTTPError as exc:
            return exc.code, json.loads(exc.read().decode("utf-8"))
        except URLError as exc:
            raise TaskServiceError(f"Task Service request failed: {exc.reason}") from exc

    def accept(self, request_id, event_id, payload=None):
        return self._request("POST", "/tasks", {
            "request_id": request_id,
            "event_id": event_id,
            "payload": {} if payload is None else payload,
        })

    def get_status(self, request_id):
        return self._request("GET", "/tasks/" + request_id)

    def health(self):
        return self._request("GET", "/health")
