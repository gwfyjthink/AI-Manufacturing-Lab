import json
import os
import socket
import subprocess
import sys
import tempfile
import threading
import time
import unittest
import urllib.error
import urllib.request
import uuid
from unittest.mock import patch

from analysis.diagnosis_task_service import (
    DiagnosisTaskService,
    ServiceAlreadyRunning,
    ServiceDraining,
    ServiceInstanceLock,
    TaskServiceAddress,
    TaskServiceClient,
)
from analysis.diagnosis_task_store import JournalCorruptionError, TaskJournal


class _ObservedLifecycleLock:
    """Lock adapter that signals only after a competing acquire really blocks."""

    def __init__(self, blocked_event):
        self._lock = threading.Lock()
        self._blocked_event = blocked_event

    def __enter__(self):
        if not self._lock.acquire(blocking=False):
            self._blocked_event.set()
            self._lock.acquire()
        return self

    def __exit__(self, _exc_type, _exc_value, _traceback):
        self._lock.release()


class TestDiagnosisTaskService(unittest.TestCase):
    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.journal_path = os.path.join(self.temp_dir.name, "tasks.jsonl")
        self.lock_path = os.path.join(self.temp_dir.name, "service.lock")
        self.journal = TaskJournal(self.journal_path)
        self.service = DiagnosisTaskService(self.journal, self.lock_path, port=0)

    def tearDown(self):
        self.service.stop()
        self.temp_dir.cleanup()

    def _start(self):
        address = self.service.start()
        self.assertEqual(self.service.state, "running")
        return address

    @staticmethod
    def _raw_request(address, method, path, token=None, payload=None):
        data = None if payload is None else json.dumps(payload).encode("utf-8")
        headers = {}
        if token is not None:
            headers["Authorization"] = "Bearer " + token
        if data is not None:
            headers["Content-Type"] = "application/json"
        request = urllib.request.Request(
            address.base_url + path, data=data, headers=headers, method=method
        )
        try:
            with urllib.request.urlopen(request, timeout=5) as response:
                return response.status, json.loads(response.read().decode("utf-8"))
        except urllib.error.HTTPError as exc:
            return exc.code, json.loads(exc.read().decode("utf-8"))

    def test_service_instance_lock_competition(self):
        first = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        second = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        first.acquire()
        try:
            with self.assertRaises(ServiceAlreadyRunning):
                second.acquire()
        finally:
            first.release()
        second.acquire()
        second.release()

    def test_failed_same_process_release_does_not_clear_owner_registration(self):
        first = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        second = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        third = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        first.acquire()
        with self.assertRaises(ServiceAlreadyRunning):
            second.acquire()
        second.release()
        second.release()
        with self.assertRaises(ServiceAlreadyRunning):
            third.acquire()
        first.release()
        first.release()
        third.acquire()
        third.release()
        third.release()

    def test_os_lock_failure_cleans_up_own_registration(self):
        lock = ServiceInstanceLock(self.lock_path, timeout_seconds=0.01)
        if os.name == "nt":
            with patch("msvcrt.locking", side_effect=OSError("injected lock failure")):
                with self.assertRaises(ServiceAlreadyRunning):
                    lock.acquire()
        else:
            with patch("fcntl.flock", side_effect=OSError("injected lock failure")):
                with self.assertRaises(ServiceAlreadyRunning):
                    lock.acquire()
        lock.release()
        lock.acquire()
        lock.release()

    def test_startup_failure_releases_service_lock_registration(self):
        with patch.object(self.journal, "replay", side_effect=JournalCorruptionError("broken")):
            with self.assertRaises(JournalCorruptionError):
                self.service.start()
        self.assertEqual(self.service.state, "stopped")
        lock = ServiceInstanceLock(self.lock_path, timeout_seconds=0.05)
        lock.acquire()
        lock.release()

    def test_second_service_start_fails_while_first_is_running(self):
        address = self._start()
        second = DiagnosisTaskService(
            TaskJournal(os.path.join(self.temp_dir.name, "other.jsonl")),
            self.lock_path,
            port=0,
            lock_timeout_seconds=0.05,
        )
        try:
            with self.assertRaises(ServiceAlreadyRunning):
                second.start()
            self.assertEqual(self.service.address.port, address.port)
        finally:
            second.stop()

    def test_independent_process_cannot_start_second_service(self):
        self._start()
        script = """import os, sys
from analysis.diagnosis_task_service import DiagnosisTaskService, ServiceAlreadyRunning
from analysis.diagnosis_task_store import TaskJournal
service = DiagnosisTaskService(TaskJournal(os.environ['TASK_JOURNAL']),
                               os.environ['TASK_LOCK'], port=0,
                               lock_timeout_seconds=.1)
try:
    service.start()
except ServiceAlreadyRunning:
    print('LOCKED')
    sys.exit(0)
else:
    service.stop()
    print('UNEXPECTEDLY_STARTED')
    sys.exit(4)
"""
        env = os.environ.copy()
        env.update(
            TASK_JOURNAL=os.path.join(self.temp_dir.name, "child.jsonl"),
            TASK_LOCK=self.lock_path,
            PYTHONIOENCODING="utf-8",
        )
        result = subprocess.run(
            [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, timeout=15,
        )
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout.strip(), "LOCKED")

    def test_service_lock_is_released_after_abnormal_process_exit(self):
        ready_path = os.path.join(self.temp_dir.name, "child-ready")
        script = """import os
from analysis.diagnosis_task_service import DiagnosisTaskService
from analysis.diagnosis_task_store import TaskJournal
service = DiagnosisTaskService(TaskJournal(os.environ['TASK_JOURNAL']),
                               os.environ['TASK_LOCK'], port=0)
service.start()
open(os.environ['TASK_READY'], 'w').close()
os._exit(17)
"""
        env = os.environ.copy()
        env.update(
            TASK_JOURNAL=self.journal_path,
            TASK_LOCK=self.lock_path,
            TASK_READY=ready_path,
            PYTHONIOENCODING="utf-8",
        )
        child = subprocess.Popen(
            [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
        )
        try:
            deadline = time.monotonic() + 15
            while not os.path.exists(ready_path) and time.monotonic() < deadline:
                if child.poll() is not None:
                    break
                time.sleep(0.02)
            self.assertTrue(os.path.exists(ready_path), child.communicate(timeout=10))
            child.wait(timeout=10)
            self.assertEqual(child.returncode, 17)
            address = self._start()
            self.assertEqual(address.host, "127.0.0.1")
        finally:
            if child.poll() is None:
                child.kill()
                child.wait(timeout=10)

    def test_correct_token_can_accept_and_query_task(self):
        address = self._start()
        request_id = str(uuid.uuid4())
        client = TaskServiceClient(address)
        status, accepted = client.accept(request_id, "EVT-API", {"source": "test"})
        self.assertEqual(status, 202)
        self.assertFalse(accepted["duplicate"])
        self.assertEqual(accepted["status"], "Accepted")
        status, task = client.get_status(request_id)
        self.assertEqual(status, 200)
        self.assertEqual(task["event_id"], "EVT-API")
        self.assertEqual(task["status"], "Accepted")

    def test_wrong_or_missing_token_is_rejected(self):
        address = self._start()
        request_id = str(uuid.uuid4())
        payload = {"request_id": request_id, "event_id": "EVT-API", "payload": {}}
        for token in (None, "wrong-token"):
            status, response = self._raw_request(address, "POST", "/tasks", token, payload)
            self.assertEqual(status, 401)
            self.assertEqual(response["error"], "unauthorized")
            status, response = self._raw_request(address, "GET", "/health", token)
            self.assertEqual(status, 401)
            self.assertEqual(response["error"], "unauthorized")
        self.assertEqual(self.journal.replay().records, ())

    def test_non_ascii_authorization_header_returns_401(self):
        address = self._start()
        request = (
            f"GET /health HTTP/1.1\r\nHost: {address.host}:{address.port}\r\n"
            .encode("ascii")
            + b"Authorization: Bearer \xff\r\nConnection: close\r\n\r\n"
        )
        with socket.create_connection((address.host, address.port), timeout=5) as connection:
            connection.sendall(request)
            response = connection.recv(4096)
        self.assertIn(b"HTTP/1.1 401", response)

    def test_get_journal_failure_returns_structured_503(self):
        address = self._start()
        request_id = str(uuid.uuid4())
        with patch.object(self.journal, "get_task", side_effect=JournalCorruptionError("corrupt")):
            status, response = self._raw_request(
                address, "GET", "/tasks/" + request_id, address.token
            )
        self.assertEqual(status, 503)
        self.assertEqual(response, {"error": "journal_unavailable"})

    def test_api_binds_only_to_loopback_address(self):
        address = self._start()
        self.assertEqual(address.host, "127.0.0.1")
        self.assertEqual(self.service.address.host, "127.0.0.1")
        self.assertEqual(self.service._server.server_address[0], "127.0.0.1")
        self.assertNotEqual(self.service._server.server_address[0], "0.0.0.0")

    def test_start_and_normal_close_release_service_lock(self):
        self._start()
        self.service.stop()
        self.assertEqual(self.service.state, "stopped")
        self.service.start()
        self.assertEqual(self.service.state, "running")
        self.service.stop()
        self.assertEqual(self.service.state, "stopped")

    def test_draining_rejects_new_task_acceptance(self):
        address = self._start()
        self.assertTrue(self.service.begin_draining())
        status, response = TaskServiceClient(address).accept(str(uuid.uuid4()), "EVT-DRAIN")
        self.assertEqual(status, 503)
        self.assertEqual(response["error"], "service_draining")
        self.assertEqual(self.journal.replay().records, ())

    def test_draining_waits_for_inflight_journal_accept_then_rejects_new_request(self):
        self._start()
        journal_entered = threading.Event()
        allow_journal_write = threading.Event()
        drain_waiting = threading.Event()
        draining_returned = threading.Event()
        results = []
        original_accept = self.journal.accept

        def blocking_accept(*args, **kwargs):
            journal_entered.set()
            if not allow_journal_write.wait(timeout=5):
                raise AssertionError("test did not release the Journal accept barrier")
            return original_accept(*args, **kwargs)

        self.journal.accept = blocking_accept
        accept_thread = threading.Thread(
            target=lambda: results.append(
                self.service.accept_task(str(uuid.uuid4()), "EVT-BLOCKED")
            )
        )
        drain_thread = threading.Thread(
            target=lambda: (self.service.begin_draining(), draining_returned.set())
        )
        original_condition_wait = self.service._condition.wait

        def observe_condition_wait(timeout=None):
            drain_waiting.set()
            return original_condition_wait(timeout)

        with patch.object(
            self.service._condition, "wait", side_effect=observe_condition_wait
        ):
            accept_thread.start()
            try:
                self.assertTrue(journal_entered.wait(timeout=5))
                drain_thread.start()
                self.assertTrue(drain_waiting.wait(timeout=5))
                self.assertEqual(self.service.state, "draining")
                self.assertFalse(draining_returned.is_set())
                allow_journal_write.set()
                accept_thread.join(timeout=5)
                drain_thread.join(timeout=5)
                self.assertFalse(accept_thread.is_alive())
                self.assertFalse(drain_thread.is_alive())
                self.assertTrue(draining_returned.is_set())
                self.assertEqual(len(results), 1)
                self.assertFalse(results[0].duplicate)
                self.assertEqual(self.service.state, "draining")
                self.assertEqual(len(self.journal.replay().records), 1)
                with self.assertRaises(ServiceDraining):
                    self.service.accept_task(str(uuid.uuid4()), "EVT-AFTER-DRAIN")
                self.assertEqual(len(self.journal.replay().records), 1)
            finally:
                allow_journal_write.set()
                accept_thread.join(timeout=5)
                if drain_thread.ident is not None:
                    drain_thread.join(timeout=5)

    def test_accept_after_draining_is_immediately_rejected_without_journal_write(self):
        self._start()
        self.assertTrue(self.service.begin_draining())
        with self.assertRaises(ServiceDraining):
            self.service.accept_task(str(uuid.uuid4()), "EVT-TOO-LATE")
        self.assertEqual(self.journal.replay().records, ())

    def test_concurrent_start_and_stop_are_serialized(self):
        replay_entered = threading.Event()
        allow_replay = threading.Event()
        stop_waiting = threading.Event()
        stop_returned = threading.Event()
        start_results = []
        stop_errors = []
        original_replay = self.journal.replay

        def blocking_replay():
            replay_entered.set()
            if not allow_replay.wait(timeout=5):
                raise AssertionError("test did not release the startup replay barrier")
            return original_replay()

        def stop_service():
            try:
                self.service.stop()
            except Exception as exc:
                stop_errors.append(exc)
            finally:
                stop_returned.set()

        self.service._lifecycle_lock = _ObservedLifecycleLock(stop_waiting)
        with patch.object(self.journal, "replay", side_effect=blocking_replay):
            start_thread = threading.Thread(target=lambda: start_results.append(self.service.start()))
            stop_thread = threading.Thread(target=stop_service)
            start_thread.start()
            try:
                self.assertTrue(replay_entered.wait(timeout=5))
                stop_thread.start()
                self.assertTrue(stop_waiting.wait(timeout=5))
                self.assertFalse(stop_returned.is_set())
                allow_replay.set()
                start_thread.join(timeout=5)
                stop_thread.join(timeout=5)
                self.assertFalse(start_thread.is_alive())
                self.assertFalse(stop_thread.is_alive())
                self.assertEqual(len(start_results), 1)
                self.assertTrue(stop_returned.is_set())
                self.assertEqual(stop_errors, [])
                self.assertEqual(self.service.state, "stopped")
            finally:
                allow_replay.set()
                start_thread.join(timeout=5)
                if stop_thread.ident is not None:
                    stop_thread.join(timeout=5)

    def test_startup_rebuilds_journal_state_without_recovery(self):
        request_id = str(uuid.uuid4())
        self.journal.accept(request_id, "EVT-REPLAY", {"source": "prior"})
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-REPLAY",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-replay",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-REPLAY",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 1, "expected_revision": 1, "projected_revision": 2,
                "worker_id": "worker-replay", "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        self.journal.append_transition(
            "CandidateReady",
            request_id=request_id,
            event_id="EVT-REPLAY",
            transition_id=str(uuid.uuid4()),
            payload={
                "candidate_ref": f"{request_id}/producer-1/{'a' * 64}.json",
                "candidate_sha256": "a" * 64,
                "producer_claim_token": 1,
            },
        )
        address = self._start()
        task = self.service.startup_tasks[request_id]
        self.assertEqual(task.status, "CandidateReady")
        self.assertEqual(task.event_id, "EVT-REPLAY")
        self.assertEqual(address.host, "127.0.0.1")
        self.assertEqual(len(self.journal.replay().records), 4)

    def test_address_client_rejects_non_loopback_host(self):
        with self.assertRaises(ValueError):
            TaskServiceClient(TaskServiceAddress("0.0.0.0", 1234, "token"))


if __name__ == "__main__":
    unittest.main(verbosity=2)
