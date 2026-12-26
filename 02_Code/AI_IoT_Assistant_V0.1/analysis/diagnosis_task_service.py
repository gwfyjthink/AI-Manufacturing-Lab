"""Single-instance loopback infrastructure for the diagnosis Task Journal.

This CR-10.2 service only accepts durable task intents and exposes Journal
status. It deliberately does not claim work, recover tasks, or call diagnosis,
Agent, RAG, Repository, or Dashboard code.
"""

import hmac
import json
import os
import secrets
import threading
import time
import uuid
from dataclasses import asdict, dataclass, field
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

from analysis.diagnosis_task_store import (
    IdempotencyKeyConflict,
    JournalTransitionConflict,
    TaskJournal,
    TaskJournalError,
)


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

    def __init__(self, journal, lock_path, port=0, lock_timeout_seconds=DEFAULT_LOCK_TIMEOUT_SECONDS):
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
                        task = service.journal.get_task(request_id)
                    except TaskJournalError:
                        self._send_json(503, {"error": "journal_unavailable"})
                        return
                    if task is None:
                        self._send_json(404, {"error": "task_not_found"})
                    else:
                        self._send_json(200, asdict(task))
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
            return self.address
        except Exception:
            try:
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
            return self.journal.accept(request_id, event_id, payload)
        finally:
            with self._condition:
                self._inflight_accepts -= 1
                if self._inflight_accepts == 0:
                    self._condition.notify_all()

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
