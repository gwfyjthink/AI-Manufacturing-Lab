import os
import subprocess
import sys
import tempfile
import threading
import time
import unittest
import uuid
from contextlib import contextmanager
from datetime import datetime, timedelta, timezone
from unittest.mock import patch

from analysis import anomaly_event_repository as repository
from analysis.anomaly_event_model import AnomalyEvent


class TestRepositoryDiagnosisAtomic(unittest.TestCase):
    EVENT_ID = "EVT-CR103-PHASE1"
    NOW = datetime(2026, 12, 27, 12, 0, tzinfo=timezone.utc)

    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.event_file = os.path.join(self.temp_dir.name, "anomaly_events.csv")
        self.event_patch = patch.object(repository, "EVENT_FILE", self.event_file)
        self.data_patch = patch.object(repository, "DATA_DIR", self.temp_dir.name)
        self.event_patch.start()
        self.data_patch.start()
        repository.save_anomaly_event(self.event())

    def tearDown(self):
        self.data_patch.stop()
        self.event_patch.stop()
        self.temp_dir.cleanup()

    def event(self):
        return AnomalyEvent(
            self.EVENT_ID, "CNC-TEST", "2026-12-27 11:59:00", 80.0, 1.6,
            "Abnormal", risk_level="High", handling_record="initial",
        )

    @staticmethod
    def request_id():
        return str(uuid.uuid4())

    def claim(self, request_id=None, lease_delta=timedelta(minutes=1)):
        return repository.claim_diagnosis(
            self.EVENT_ID,
            expected_revision=1,
            request_id=request_id or self.request_id(),
            worker_id="service-boot-a/worker-1",
            now=self.NOW,
            lease_until=self.NOW + lease_delta,
        )

    def report_ref(self, request_id, marker="a"):
        digest = (marker * 64)[:64]
        return f"reports/diagnosis/{request_id}/{digest}.md"

    def run_with_lock_order(self, first_name, first_operation, second_name, second_operation):
        """Run real repository operations with the first caller holding the real lock."""
        real_lock = repository._repository_lock
        first_inside_lock = threading.Event()
        release_first = threading.Event()
        second_started = threading.Event()
        results = {}
        errors = {}

        @contextmanager
        def observed_lock():
            with real_lock():
                if threading.current_thread().name == first_name and not first_inside_lock.is_set():
                    first_inside_lock.set()
                    if not release_first.wait(timeout=5):
                        raise TimeoutError("test did not release the first repository operation")
                yield

        def invoke(name, operation, started=None):
            if started is not None:
                started.set()
            try:
                results[name] = operation()
            except BaseException as exc:
                errors[name] = exc

        first_thread = threading.Thread(
            name=first_name, target=invoke, args=(first_name, first_operation)
        )
        second_thread = threading.Thread(
            name=second_name,
            target=invoke,
            args=(second_name, second_operation, second_started),
        )
        with patch.object(repository, "_repository_lock", new=observed_lock):
            first_thread.start()
            try:
                self.assertTrue(first_inside_lock.wait(timeout=5), "first operation did not hold the lock")
                second_thread.start()
                self.assertTrue(second_started.wait(timeout=5), "second operation did not start")
            finally:
                release_first.set()
            first_thread.join(timeout=5)
            second_thread.join(timeout=5)

        self.assertFalse(first_thread.is_alive(), "first repository operation did not finish")
        self.assertFalse(second_thread.is_alive(), "second repository operation did not finish")
        self.assertEqual(errors, {})
        self.assertEqual(set(results), {first_name, second_name})
        return results

    def test_claim_is_atomic_and_same_request_replay_is_read_only(self):
        request_id = self.request_id()
        result = self.claim(request_id)
        self.assertEqual(result.status, "claimed")
        self.assertEqual(result.event.revision, 2)
        self.assertEqual(result.event.diagnosis_status, "Running")
        self.assertEqual(result.event.diagnosis_attempts, 1)
        self.assertEqual(result.event.diagnosis_claim_token, 1)
        self.assertEqual(result.event.diagnosis_request_id, request_id)
        self.assertEqual(result.event.diagnosis_worker_id, "service-boot-a/worker-1")

        replay = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=1, request_id=request_id,
            worker_id="service-boot-a/worker-1", now=self.NOW,
            lease_until=self.NOW + timedelta(minutes=2),
        )
        self.assertEqual(replay.status, "already_claimed")
        self.assertEqual(replay.event.revision, 2)
        self.assertEqual(replay.event.diagnosis_lease_until, result.event.diagnosis_lease_until)

    def test_claim_uses_fixed_utc_time_and_rejects_expired_or_naive_values(self):
        equal = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=1, request_id=self.request_id(),
            worker_id="worker-a", now=self.NOW, lease_until=self.NOW,
        )
        self.assertEqual(equal.status, "invalid_lease")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).revision, 1)
        with self.assertRaisesRegex(ValueError, "timezone-aware UTC"):
            repository.claim_diagnosis(
                self.EVENT_ID, expected_revision=1, request_id=self.request_id(),
                worker_id="worker-a", now=self.NOW.replace(tzinfo=None),
                lease_until=self.NOW + timedelta(minutes=1),
            )
        non_utc = self.NOW.astimezone(timezone(timedelta(hours=8)))
        with self.assertRaisesRegex(ValueError, "timezone-aware UTC"):
            repository.claim_diagnosis(
                self.EVENT_ID, expected_revision=1, request_id=self.request_id(),
                worker_id="worker-a", now=non_utc,
                lease_until=non_utc + timedelta(minutes=1),
            )
        with self.assertRaisesRegex(ValueError, "canonical lowercase UUID4"):
            repository.claim_diagnosis(
                self.EVENT_ID, expected_revision=1, request_id="NOT-A-UUID",
                worker_id="worker-a", now=self.NOW,
                lease_until=self.NOW + timedelta(minutes=1),
            )

    def test_failed_retry_requires_new_request_and_increments_attempt_only_on_claim(self):
        first = self.claim()
        failed = repository.fail_diagnosis(
            self.EVENT_ID, expected_revision=first.current_revision,
            request_id=first.event.diagnosis_request_id,
            claim_token=first.claim_token, worker_id=first.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=1), error_code="AgentError",
            error_message="mock failure",
        )
        self.assertEqual(failed.status, "updated")
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.diagnosis_attempts, 1)
        self.assertEqual(current.diagnosis_claim_token, 1)

        same_id = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=current.revision,
            request_id=current.diagnosis_request_id,
            worker_id="service-boot-b/worker-1", now=self.NOW + timedelta(seconds=2),
            lease_until=self.NOW + timedelta(minutes=2), retry=True,
        )
        self.assertEqual(same_id.status, "request_reuse")
        retry_id = self.request_id()
        retried = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=current.revision,
            request_id=retry_id, worker_id="service-boot-b/worker-1",
            now=self.NOW + timedelta(seconds=2),
            lease_until=self.NOW + timedelta(minutes=2), retry=True,
        )
        self.assertEqual(retried.status, "claimed")
        self.assertEqual(retried.event.diagnosis_attempts, 2)
        self.assertEqual(retried.event.diagnosis_claim_token, 2)
        self.assertEqual(retried.event.revision, current.revision + 1)

    def test_renew_requires_current_live_claim_and_increments_revision_only(self):
        claimed = self.claim()
        renewed = repository.renew_diagnosis_lease(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=10),
            lease_until=self.NOW + timedelta(minutes=2),
        )
        self.assertEqual(renewed.status, "renewed")
        self.assertEqual(renewed.event.revision, 3)
        self.assertEqual(renewed.event.diagnosis_claim_token, 1)
        self.assertEqual(renewed.event.diagnosis_attempts, 1)

        stale = repository.renew_diagnosis_lease(
            self.EVENT_ID, expected_revision=2,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=11),
            lease_until=self.NOW + timedelta(minutes=3),
        )
        self.assertEqual(stale.status, "revision_conflict")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).revision, 3)

    def test_recovery_at_lease_boundary_marks_interrupted_without_new_attempt(self):
        lease = self.NOW + timedelta(seconds=30)
        claimed = self.claim(lease_delta=timedelta(seconds=30))
        recovered = repository.recover_expired_diagnosis(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, now=lease, reason="Interrupted: service restart",
        )
        self.assertEqual(recovered.status, "updated")
        self.assertEqual(recovered.event.revision, 3)
        self.assertEqual(recovered.event.diagnosis_status, "Failed")
        self.assertEqual(recovered.event.diagnosis_error, "Interrupted: service restart")
        self.assertEqual(recovered.event.diagnosis_attempts, 1)
        self.assertEqual(recovered.event.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(recovered.event.diagnosis_worker_id, "")
        self.assertEqual(recovered.event.diagnosis_lease_until, "")

    def test_candidate_adoption_fences_old_worker_and_new_worker_can_commit(self):
        old_lease = self.NOW + timedelta(seconds=30)
        claimed = self.claim(lease_delta=timedelta(seconds=30))
        early = repository.adopt_candidate_commit(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            expired_claim_token=claimed.claim_token,
            recovery_worker_id="service-boot-b/recovery-1",
            now=old_lease - timedelta(microseconds=1),
            lease_until=old_lease + timedelta(minutes=1),
        )
        self.assertEqual(early.status, "lease_active")
        invalid_new_lease = repository.adopt_candidate_commit(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            expired_claim_token=claimed.claim_token,
            recovery_worker_id="service-boot-b/recovery-1", now=old_lease,
            lease_until=old_lease,
        )
        self.assertEqual(invalid_new_lease.status, "invalid_lease")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).revision, 2)

        adopted = repository.adopt_candidate_commit(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            expired_claim_token=claimed.claim_token,
            recovery_worker_id="service-boot-b/recovery-1", now=old_lease,
            lease_until=old_lease + timedelta(minutes=1),
        )
        self.assertEqual(adopted.status, "adopted")
        self.assertEqual(adopted.event.diagnosis_claim_token, claimed.claim_token + 1)
        self.assertEqual(adopted.event.diagnosis_attempts, claimed.event.diagnosis_attempts)
        self.assertEqual(adopted.event.diagnosis_request_id, claimed.event.diagnosis_request_id)

        old_result = repository.commit_diagnosis(
            self.EVENT_ID, expected_revision=adopted.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=old_lease, result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
        )
        self.assertEqual(old_result.status, "stale_claim")
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.diagnosis_status, "Running")

        committed = repository.commit_diagnosis(
            self.EVENT_ID, expected_revision=adopted.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=adopted.claim_token, worker_id="service-boot-b/recovery-1",
            now=old_lease + timedelta(seconds=1),
            result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
        )
        self.assertEqual(committed.status, "updated")
        self.assertEqual(committed.event.diagnosis_status, "Success")
        self.assertEqual(committed.event.revision, adopted.current_revision + 1)
        self.assertEqual(committed.event.diagnosis_claim_token, adopted.claim_token)
        self.assertEqual(committed.event.diagnosis_worker_id, "service-boot-b/recovery-1")
        self.assertEqual(committed.event.diagnosis_lease_until, "")

    def test_commit_rejects_expired_lease_and_noncanonical_report_reference(self):
        claimed = self.claim(lease_delta=timedelta(seconds=30))
        kwargs = dict(
            event_id=self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
        )
        expired = repository.commit_diagnosis(
            **kwargs, now=self.NOW + timedelta(seconds=30),
            result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
        )
        self.assertEqual(expired.status, "lease_expired")
        with self.assertRaisesRegex(ValueError, "canonical request-scoped"):
            repository.commit_diagnosis(
                **kwargs, now=self.NOW + timedelta(seconds=1),
                result_fields={"report": "../outside.md"},
            )
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Running")

    def test_wrong_request_worker_and_token_cannot_renew_or_fail(self):
        claimed = self.claim()
        common = dict(
            event_id=self.EVENT_ID, expected_revision=claimed.current_revision,
            claim_token=claimed.claim_token, now=self.NOW + timedelta(seconds=1),
        )
        wrong_worker = repository.renew_diagnosis_lease(
            **common, request_id=claimed.event.diagnosis_request_id,
            worker_id="different-worker", lease_until=self.NOW + timedelta(minutes=2),
        )
        wrong_request = repository.fail_diagnosis(
            **common, request_id=self.request_id(),
            worker_id=claimed.event.diagnosis_worker_id,
            error_code="Error", error_message="wrong request",
        )
        wrong_token = repository.fail_diagnosis(
            **{**common, "claim_token": claimed.claim_token + 1},
            request_id=claimed.event.diagnosis_request_id,
            worker_id=claimed.event.diagnosis_worker_id,
            error_code="Error", error_message="wrong token",
        )
        self.assertEqual(wrong_worker.status, "stale_claim")
        self.assertEqual(wrong_request.status, "stale_claim")
        self.assertEqual(wrong_token.status, "stale_claim")
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.revision, claimed.current_revision)
        self.assertEqual(current.diagnosis_status, "Running")

    def test_attempt_limit_is_enforced_without_revision_or_token_change(self):
        current = repository.find_anomaly_event(self.EVENT_ID)
        for attempt in range(3):
            now = self.NOW + timedelta(seconds=attempt * 3)
            claimed = repository.claim_diagnosis(
                self.EVENT_ID, expected_revision=current.revision,
                request_id=self.request_id(), worker_id=f"worker-{attempt}",
                now=now, lease_until=now + timedelta(minutes=1),
                retry=current.diagnosis_status == "Failed",
            )
            self.assertEqual(claimed.status, "claimed")
            self.assertEqual(claimed.event.diagnosis_attempts, attempt + 1)
            self.assertEqual(claimed.event.diagnosis_claim_token, attempt + 1)
            current = claimed.event
            if attempt < 2:
                failed = repository.fail_diagnosis(
                    self.EVENT_ID, expected_revision=current.revision,
                    request_id=current.diagnosis_request_id,
                    claim_token=current.diagnosis_claim_token,
                    worker_id=current.diagnosis_worker_id,
                    now=now + timedelta(seconds=1), error_code="AgentError",
                    error_message="injected",
                )
                self.assertEqual(failed.status, "updated")
                current = failed.event

        failed = repository.fail_diagnosis(
            self.EVENT_ID, expected_revision=current.revision,
            request_id=current.diagnosis_request_id,
            claim_token=current.diagnosis_claim_token,
            worker_id=current.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=7), error_code="AgentError",
            error_message="third attempt failed",
        )
        self.assertEqual(failed.status, "updated")
        current = failed.event

        denied = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=current.revision,
            request_id=self.request_id(), worker_id="worker-final",
            now=self.NOW + timedelta(seconds=10),
            lease_until=self.NOW + timedelta(minutes=2), retry=True,
        )
        self.assertEqual(denied.status, "attempt_limit")
        after = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(after.revision, current.revision)
        self.assertEqual(after.diagnosis_claim_token, 3)
        self.assertEqual(after.diagnosis_attempts, 3)

    def test_closed_event_rejects_old_commit_and_cannot_be_reopened(self):
        claimed = self.claim()
        committed = repository.commit_diagnosis(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=1),
            result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
        )
        self.assertEqual(committed.status, "updated")
        closed_event = repository.find_anomaly_event(self.EVENT_ID)
        closed_event.process_status = "Closed"
        closed = repository.update_event(closed_event, expected_revision=committed.current_revision)
        self.assertEqual(closed.status, "updated")

        old_commit = repository.commit_diagnosis(
            self.EVENT_ID, expected_revision=closed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=2),
            result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id, "b")},
        )
        self.assertEqual(old_commit.status, "closed")
        latest = repository.find_anomaly_event(self.EVENT_ID)
        latest.process_status = "Open"
        reopen = repository.update_event(latest, expected_revision=latest.revision)
        self.assertEqual(reopen.status, "closed")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).process_status, "Closed")

    def test_not_found_and_revision_conflict_are_distinct(self):
        missing = repository.claim_diagnosis(
            "EVT-MISSING", expected_revision=1, request_id=self.request_id(),
            worker_id="worker-a", now=self.NOW,
            lease_until=self.NOW + timedelta(minutes=1),
        )
        self.assertEqual(missing.status, "not_found")
        conflict = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=2, request_id=self.request_id(),
            worker_id="worker-a", now=self.NOW,
            lease_until=self.NOW + timedelta(minutes=1),
        )
        self.assertEqual(conflict.status, "revision_conflict")
        self.assertEqual(conflict.current_revision, 1)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).revision, 1)

    def test_close_and_claim_are_serialized_and_running_diagnosis_cannot_close(self):
        close_first = repository.find_anomaly_event(self.EVENT_ID)
        close_first.process_status = "Closed"
        closed = repository.update_event(close_first, expected_revision=1)
        self.assertEqual(closed.status, "updated")
        rejected_claim = repository.claim_diagnosis(
            self.EVENT_ID, expected_revision=2, request_id=self.request_id(),
            worker_id="worker-a", now=self.NOW,
            lease_until=self.NOW + timedelta(minutes=1),
        )
        self.assertEqual(rejected_claim.status, "closed")

        # Use a second isolated event to exercise the opposite linearized order.
        second = AnomalyEvent(
            "EVT-CR103-RUNNING", "CNC-TEST-2", "2026-12-27 11:59:00", 81.0, 1.7,
            "Abnormal",
        )
        repository.save_anomaly_event(second)
        claimed = repository.claim_diagnosis(
            second.event_id, expected_revision=1, request_id=self.request_id(),
            worker_id="worker-a", now=self.NOW,
            lease_until=self.NOW + timedelta(minutes=1),
        )
        close_attempt = repository.find_anomaly_event(second.event_id)
        close_attempt.process_status = "Closed"
        close_result = repository.update_event(close_attempt, expected_revision=claimed.current_revision)
        self.assertEqual(close_result.status, "diagnosis_running")
        self.assertEqual(repository.find_anomaly_event(second.event_id).process_status, "Open")

    def test_write_failure_during_claim_preserves_original_csv_bytes(self):
        with open(self.event_file, "rb") as file:
            original = file.read()
        with patch("analysis.anomaly_event_repository.os.replace", side_effect=OSError("injected")):
            with self.assertRaises(repository.RepositoryWriteError):
                self.claim()
        with open(self.event_file, "rb") as file:
            self.assertEqual(file.read(), original)
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.revision, 1)
        self.assertEqual(event.diagnosis_status, "Pending")

    def test_two_processes_racing_to_claim_only_write_one_running_claim(self):
        ready_dir = os.path.join(self.temp_dir.name, "ready")
        os.mkdir(ready_dir)
        go_file = os.path.join(self.temp_dir.name, "go")
        script = r"""
import os, time
from datetime import datetime, timedelta, timezone
from analysis import anomaly_event_repository as r
r.EVENT_FILE = os.environ['CR103_EVENT_FILE']
r.DATA_DIR = os.path.dirname(r.EVENT_FILE)
ready = os.path.join(os.environ['CR103_READY_DIR'], os.environ['CR103_LABEL'])
open(ready, 'w').close()
while not os.path.exists(os.environ['CR103_GO_FILE']):
    time.sleep(.01)
now = datetime(2026, 12, 27, 12, 0, tzinfo=timezone.utc)
result = r.claim_diagnosis(
    'EVT-CR103-PHASE1', expected_revision=1,
    request_id=os.environ['CR103_REQUEST_ID'], worker_id=os.environ['CR103_LABEL'],
    now=now, lease_until=now + timedelta(minutes=1),
)
print(result.status)
"""
        processes = []
        for label in ("worker-a", "worker-b"):
            env = os.environ.copy()
            env.update(
                CR103_EVENT_FILE=self.event_file,
                CR103_READY_DIR=ready_dir,
                CR103_GO_FILE=go_file,
                CR103_LABEL=label,
                CR103_REQUEST_ID=self.request_id(),
                PYTHONIOENCODING="utf-8",
            )
            processes.append(subprocess.Popen(
                [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
            ))
        try:
            deadline = time.monotonic() + 15
            while len(os.listdir(ready_dir)) < 2 and time.monotonic() < deadline:
                time.sleep(0.02)
            self.assertEqual(len(os.listdir(ready_dir)), 2, "child processes did not reach barrier")
            with open(go_file, "w"):
                pass
            outputs = [process.communicate(timeout=20) for process in processes]
            self.assertTrue(all(process.returncode == 0 for process in processes), outputs)
            statuses = [stdout.strip() for stdout, _ in outputs]
            self.assertCountEqual(statuses, ["claimed", "already_running"])
            current = repository.find_anomaly_event(self.EVENT_ID)
            self.assertEqual(current.revision, 2)
            self.assertEqual(current.diagnosis_attempts, 1)
            self.assertEqual(current.diagnosis_claim_token, 1)
        finally:
            if not os.path.exists(go_file):
                with open(go_file, "w"):
                    pass
            for process in processes:
                if process.poll() is None:
                    process.wait(timeout=10)

    def test_close_then_commit_race_close_is_rejected_then_commit_succeeds(self):
        claimed = self.claim()
        close_snapshot = repository.find_anomaly_event(self.EVENT_ID)
        close_snapshot.process_status = "Closed"

        def commit():
            return repository.commit_diagnosis(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token,
                worker_id=claimed.event.diagnosis_worker_id,
                now=self.NOW + timedelta(seconds=1),
                result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
            )

        results = self.run_with_lock_order(
            "close-first", lambda: repository.update_event(
                close_snapshot, expected_revision=claimed.current_revision
            ),
            "commit-second", commit,
        )
        self.assertEqual(results["close-first"].status, "diagnosis_running")
        self.assertEqual(results["commit-second"].status, "updated")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Open")
        self.assertEqual(final.diagnosis_status, "Success")
        self.assertEqual(final.revision, claimed.current_revision + 1)
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_worker_id, claimed.event.diagnosis_worker_id)
        self.assertEqual(final.diagnosis_lease_until, "")

    def test_commit_then_close_race_success_is_closed_on_latest_revision(self):
        claimed = self.claim()

        def commit():
            return repository.commit_diagnosis(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token,
                worker_id=claimed.event.diagnosis_worker_id,
                now=self.NOW + timedelta(seconds=1),
                result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
            )

        def close_latest():
            event = repository.find_anomaly_event(self.EVENT_ID)
            event.process_status = "Closed"
            return repository.update_event(event, expected_revision=event.revision)

        results = self.run_with_lock_order("commit-first", commit, "close-second", close_latest)
        self.assertEqual(results["commit-first"].status, "updated")
        self.assertEqual(results["close-second"].status, "updated")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Closed")
        self.assertEqual(final.diagnosis_status, "Success")
        self.assertEqual(final.revision, claimed.current_revision + 2)
        self.assertEqual(final.report, self.report_ref(claimed.event.diagnosis_request_id))
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_worker_id, claimed.event.diagnosis_worker_id)
        self.assertEqual(final.diagnosis_lease_until, "")

        stale_worker = repository.fail_diagnosis(
            self.EVENT_ID, expected_revision=final.revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=2), error_code="LateFailure",
            error_message="must not replace committed result",
        )
        self.assertEqual(stale_worker.status, "closed")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Success")

    def test_close_then_renew_race_close_is_rejected_then_renew_succeeds(self):
        claimed = self.claim()
        close_snapshot = repository.find_anomaly_event(self.EVENT_ID)
        close_snapshot.process_status = "Closed"

        def renew():
            return repository.renew_diagnosis_lease(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token,
                worker_id=claimed.event.diagnosis_worker_id,
                now=self.NOW + timedelta(seconds=10),
                lease_until=self.NOW + timedelta(minutes=2),
            )

        results = self.run_with_lock_order(
            "close-first", lambda: repository.update_event(
                close_snapshot, expected_revision=claimed.current_revision
            ),
            "renew-second", renew,
        )
        self.assertEqual(results["close-first"].status, "diagnosis_running")
        self.assertEqual(results["renew-second"].status, "renewed")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Open")
        self.assertEqual(final.diagnosis_status, "Running")
        self.assertEqual(final.revision, claimed.current_revision + 1)
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_worker_id, claimed.event.diagnosis_worker_id)
        self.assertEqual(final.diagnosis_lease_until, (self.NOW + timedelta(minutes=2)).isoformat())

    def test_renew_then_close_race_renew_succeeds_but_close_is_rejected(self):
        claimed = self.claim()

        def renew():
            return repository.renew_diagnosis_lease(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token,
                worker_id=claimed.event.diagnosis_worker_id,
                now=self.NOW + timedelta(seconds=10),
                lease_until=self.NOW + timedelta(minutes=2),
            )

        def close_latest():
            event = repository.find_anomaly_event(self.EVENT_ID)
            event.process_status = "Closed"
            return repository.update_event(event, expected_revision=event.revision)

        results = self.run_with_lock_order("renew-first", renew, "close-second", close_latest)
        self.assertEqual(results["renew-first"].status, "renewed")
        self.assertEqual(results["close-second"].status, "diagnosis_running")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Open")
        self.assertEqual(final.diagnosis_status, "Running")
        self.assertEqual(final.revision, claimed.current_revision + 1)
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_worker_id, claimed.event.diagnosis_worker_id)
        self.assertEqual(final.diagnosis_lease_until, (self.NOW + timedelta(minutes=2)).isoformat())

        stale_renew = repository.renew_diagnosis_lease(
            self.EVENT_ID, expected_revision=claimed.current_revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=self.NOW + timedelta(seconds=11),
            lease_until=self.NOW + timedelta(minutes=3),
        )
        self.assertEqual(stale_renew.status, "revision_conflict")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_lease_until,
                         (self.NOW + timedelta(minutes=2)).isoformat())

    def test_close_then_recovery_race_close_is_rejected_then_recovery_marks_failed(self):
        claimed = self.claim(lease_delta=timedelta(seconds=30))
        close_snapshot = repository.find_anomaly_event(self.EVENT_ID)
        close_snapshot.process_status = "Closed"
        expired_at = self.NOW + timedelta(seconds=30)

        def recover():
            return repository.recover_expired_diagnosis(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token, now=expired_at,
                reason="Interrupted: expired lease",
            )

        results = self.run_with_lock_order(
            "close-first", lambda: repository.update_event(
                close_snapshot, expected_revision=claimed.current_revision
            ),
            "recovery-second", recover,
        )
        self.assertEqual(results["close-first"].status, "diagnosis_running")
        self.assertEqual(results["recovery-second"].status, "updated")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Open")
        self.assertEqual(final.diagnosis_status, "Failed")
        self.assertEqual(final.diagnosis_error, "Interrupted: expired lease")
        self.assertEqual(final.revision, claimed.current_revision + 1)
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_attempts, claimed.event.diagnosis_attempts)
        self.assertEqual(final.diagnosis_worker_id, "")
        self.assertEqual(final.diagnosis_lease_until, "")

    def test_recovery_then_close_race_recovery_succeeds_then_close_succeeds(self):
        claimed = self.claim(lease_delta=timedelta(seconds=30))
        expired_at = self.NOW + timedelta(seconds=30)

        def recover():
            return repository.recover_expired_diagnosis(
                self.EVENT_ID, expected_revision=claimed.current_revision,
                request_id=claimed.event.diagnosis_request_id,
                claim_token=claimed.claim_token, now=expired_at,
                reason="Interrupted: expired lease",
            )

        def close_latest():
            event = repository.find_anomaly_event(self.EVENT_ID)
            event.process_status = "Closed"
            return repository.update_event(event, expected_revision=event.revision)

        results = self.run_with_lock_order("recovery-first", recover, "close-second", close_latest)
        self.assertEqual(results["recovery-first"].status, "updated")
        self.assertEqual(results["close-second"].status, "updated")
        final = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final.process_status, "Closed")
        self.assertEqual(final.diagnosis_status, "Failed")
        self.assertEqual(final.diagnosis_error, "Interrupted: expired lease")
        self.assertEqual(final.revision, claimed.current_revision + 2)
        self.assertEqual(final.diagnosis_claim_token, claimed.claim_token)
        self.assertEqual(final.diagnosis_attempts, claimed.event.diagnosis_attempts)
        self.assertEqual(final.diagnosis_worker_id, "")
        self.assertEqual(final.diagnosis_lease_until, "")

        old_worker = repository.commit_diagnosis(
            self.EVENT_ID, expected_revision=final.revision,
            request_id=claimed.event.diagnosis_request_id,
            claim_token=claimed.claim_token, worker_id=claimed.event.diagnosis_worker_id,
            now=expired_at + timedelta(seconds=1),
            result_fields={"report": self.report_ref(claimed.event.diagnosis_request_id)},
        )
        self.assertEqual(old_worker.status, "closed")
        after = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(after.process_status, "Closed")
        self.assertEqual(after.diagnosis_status, "Failed")

    def test_all_lease_cas_call_time_provider_only_after_sidecar_lock(self):
        for operation in ("claim", "renew", "recover", "adopt", "commit", "fail"):
            with self.subTest(operation=operation), tempfile.TemporaryDirectory() as root:
                event_path = os.path.join(root, "anomaly_events.csv")
                clock_value = [self.NOW]
                provider_called = threading.Event()
                lock_attempted = threading.Event()

                def provider():
                    provider_called.set()
                    return clock_value[0]

                with patch.object(repository, "EVENT_FILE", event_path), patch.object(
                    repository, "DATA_DIR", root
                ):
                    repository.save_anomaly_event(self.event())
                    event = repository.find_anomaly_event(self.EVENT_ID)
                    request_id = self.request_id()
                    old_lease = self.NOW + timedelta(seconds=5)
                    if operation != "claim":
                        claimed = repository.claim_diagnosis(
                            self.EVENT_ID, expected_revision=event.revision,
                            request_id=request_id, worker_id="worker-a", now=self.NOW,
                            lease_until=old_lease,
                        )
                        self.assertEqual(claimed.status, "claimed")
                        event = claimed.event

                    if operation == "claim":
                        def invoke():
                            return repository.claim_diagnosis(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id, worker_id="worker-a", now=provider,
                                lease_until=old_lease,
                            )
                    elif operation == "renew":
                        def invoke():
                            return repository.renew_diagnosis_lease(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id, claim_token=event.diagnosis_claim_token,
                                worker_id="worker-a", now=provider,
                                lease_until=self.NOW + timedelta(seconds=30),
                            )
                    elif operation == "recover":
                        def invoke():
                            return repository.recover_expired_diagnosis(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id, claim_token=event.diagnosis_claim_token,
                                now=provider, reason="Interrupted",
                            )
                    elif operation == "adopt":
                        def invoke():
                            return repository.adopt_candidate_commit(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id,
                                expired_claim_token=event.diagnosis_claim_token,
                                recovery_worker_id="worker-b", now=provider,
                                lease_until=self.NOW + timedelta(seconds=30),
                            )
                    elif operation == "commit":
                        def invoke():
                            return repository.commit_diagnosis(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id, claim_token=event.diagnosis_claim_token,
                                worker_id="worker-a", now=provider,
                                result_fields={"report": self.report_ref(request_id)},
                            )
                    else:
                        def invoke():
                            return repository.fail_diagnosis(
                                self.EVENT_ID, expected_revision=event.revision,
                                request_id=request_id, claim_token=event.diagnosis_claim_token,
                                worker_id="worker-a", now=provider,
                                error_code="test", error_message="expired",
                            )

                    result_box = []
                    real_lock = repository._repository_lock

                    @contextmanager
                    def observed_lock():
                        lock_attempted.set()
                        with real_lock():
                            yield

                    with real_lock():
                        with patch.object(repository, "_repository_lock", new=observed_lock):
                            thread = threading.Thread(target=lambda: result_box.append(invoke()))
                            thread.start()
                            self.assertTrue(lock_attempted.wait(2), operation)
                            self.assertFalse(provider_called.is_set(), operation)
                            clock_value[0] = old_lease
                    thread.join(3)
                    self.assertFalse(thread.is_alive(), operation)
                    self.assertTrue(provider_called.is_set(), operation)
                    self.assertEqual(len(result_box), 1, operation)
                    expected = {
                        "claim": "invalid_lease", "renew": "lease_expired",
                        "recover": "updated", "adopt": "adopted",
                        "commit": "lease_expired", "fail": "lease_expired",
                    }[operation]
                    self.assertEqual(result_box[0].status, expected, operation)


if __name__ == "__main__":
    unittest.main(verbosity=2)
