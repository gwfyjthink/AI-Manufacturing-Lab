import json
import os
import subprocess
import sys
import tempfile
import time
import unittest
import uuid
from unittest.mock import patch

from analysis import diagnosis_task_store as store


class TestDiagnosisTaskStore(unittest.TestCase):
    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.path = os.path.join(self.temp_dir.name, "diagnosis_task_events.jsonl")
        self.journal = store.TaskJournal(self.path)

    def tearDown(self):
        self.temp_dir.cleanup()

    @staticmethod
    def request_id():
        return str(uuid.uuid4())

    def test_duplicate_request_submission_is_idempotent(self):
        request_id = self.request_id()
        first = self.journal.accept(request_id, "EVT-001", {"source": "dashboard"})
        replay = self.journal.accept(request_id, "EVT-001", {"source": "dashboard"})

        self.assertFalse(first.duplicate)
        self.assertTrue(replay.duplicate)
        self.assertEqual(first.record.sequence, replay.record.sequence)
        self.assertEqual(len(self.journal.replay().records), 1)

    def test_request_id_cannot_be_bound_to_another_event(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")

        with self.assertRaises(store.IdempotencyKeyConflict):
            self.journal.accept(request_id, "EVT-002")

        self.assertEqual(len(self.journal.replay().records), 1)

    def test_request_id_replay_with_changed_payload_is_rejected(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001", {"mode": "submit"})

        with self.assertRaises(store.IdempotencyKeyConflict):
            self.journal.accept(request_id, "EVT-001", {"mode": "retry"})

        self.assertEqual(len(self.journal.replay().records), 1)

    def test_normal_append_and_read_validates_hash_chain(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        transitions = [
            ("CandidateReady", "candidate", {"artifact_ref": "candidate/1.json"}),
            ("CommitIntent", "commit-intent", {"claim_token": 4, "expected_revision": 8}),
            ("CommitConfirmed", "commit-confirmed", {"claim_token": 4, "projected_revision": 9}),
        ]
        for event_type, transition_id, payload in transitions:
            self.journal.append_transition(
                event_type,
                request_id=request_id,
                event_id="EVT-001",
                transition_id=transition_id,
                payload=payload,
            )

        replay = self.journal.replay()
        self.assertEqual([record.sequence for record in replay.records], [1, 2, 3, 4])
        self.assertEqual(replay.tasks[request_id].status, "Success")
        self.assertEqual(replay.tasks[request_id].claim_token, 4)
        self.assertEqual(replay.tasks[request_id].revision, 9)

    def test_restart_rebuilds_request_state(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id="claim-1", payload={"claim_token": 1, "attempts": 1},
        )
        self.journal.append_transition(
            "CandidateReady", request_id=request_id, event_id="EVT-001",
            transition_id="candidate-1", payload={"artifact_ref": "candidate/1.json"},
        )

        restarted = store.TaskJournal(self.path)
        task = restarted.get_task(request_id)
        self.assertIsNotNone(task)
        self.assertEqual(task.event_id, "EVT-001")
        self.assertEqual(task.status, "CandidateReady")
        self.assertEqual(task.claim_token, 1)
        self.assertEqual(task.attempts, 1)

    def test_partial_tail_is_quarantined_and_valid_prefix_recovers(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        partial = b'{"sequence":2,"request_id":"unfinished"'
        with open(self.path, "ab") as file:
            file.write(partial)

        replay = self.journal.replay()
        self.assertTrue(replay.repaired_partial_tail)
        self.assertEqual(replay.discarded_partial_bytes, len(partial))
        self.assertEqual(len(replay.records), 1)
        self.assertTrue(os.path.exists(replay.quarantine_path))
        with open(replay.quarantine_path, "rb") as file:
            self.assertEqual(file.read(), partial)

        appended = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id="claim-intent-1", payload={"claim_token": 1},
        )
        self.assertEqual(appended.record.sequence, 2)

    def test_fsync_failure_does_not_return_accepted_and_retry_is_idempotent(self):
        request_id = self.request_id()
        with patch.object(store.os, "fsync", side_effect=[OSError("disk sync failed"), None]):
            with self.assertRaises(store.JournalWriteError):
                self.journal.accept(request_id, "EVT-001")
            retry = self.journal.accept(request_id, "EVT-001")

        self.assertTrue(retry.duplicate)
        self.assertEqual(retry.task.status, "Accepted")
        self.assertEqual(len(self.journal.replay().records), 1)

    def test_partial_append_failure_is_repaired_before_retry(self):
        request_id = self.request_id()
        real_write = os.write
        first_call = {"pending": True}

        def fail_after_partial(descriptor, data):
            if first_call["pending"]:
                first_call["pending"] = False
                real_write(descriptor, bytes(data[:12]))
                raise OSError("simulated interrupted append")
            return real_write(descriptor, data)

        with patch.object(store.os, "write", side_effect=fail_after_partial):
            with self.assertRaises(store.JournalWriteError):
                self.journal.accept(request_id, "EVT-001")

        repaired = self.journal.replay()
        self.assertTrue(repaired.repaired_partial_tail)
        self.assertEqual(repaired.records, ())
        accepted = self.journal.accept(request_id, "EVT-001")
        self.assertFalse(accepted.duplicate)
        self.assertEqual(accepted.task.status, "Accepted")

    def test_replayed_transition_id_does_not_append_duplicate_event(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        kwargs = {
            "request_id": request_id,
            "event_id": "EVT-001",
            "transition_id": "candidate-ready-1",
            "payload": {"artifact_ref": "candidate/1.json"},
        }
        first = self.journal.append_transition("CandidateReady", **kwargs)
        replay = self.journal.append_transition("CandidateReady", **kwargs)

        self.assertFalse(first.duplicate)
        self.assertTrue(replay.duplicate)
        self.assertEqual(len(self.journal.replay().records), 2)

    def test_transition_id_reuse_with_changed_data_is_rejected(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        self.journal.append_transition(
            "CommitIntent", request_id=request_id, event_id="EVT-001",
            transition_id="commit-1", payload={"claim_token": 1},
        )

        with self.assertRaises(store.JournalTransitionConflict):
            self.journal.append_transition(
                "CommitIntent", request_id=request_id, event_id="EVT-001",
                transition_id="commit-1", payload={"claim_token": 2},
            )

    def test_complete_corrupt_record_fails_closed_without_modification(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        with open(self.path, "rb") as file:
            record = json.loads(file.read())
        record["event_id"] = "EVT-TAMPERED"
        with open(self.path, "wb") as file:
            file.write((json.dumps(record, ensure_ascii=False) + "\n").encode("utf-8"))
        with open(self.path, "rb") as file:
            corrupted = file.read()

        with self.assertRaises(store.JournalCorruptionError):
            self.journal.replay()

        with open(self.path, "rb") as file:
            self.assertEqual(file.read(), corrupted)

    def test_two_processes_append_without_losing_records(self):
        ready_dir = os.path.join(self.temp_dir.name, "ready")
        os.mkdir(ready_dir)
        go_file = os.path.join(self.temp_dir.name, "go")
        script = """import os, time
from analysis.diagnosis_task_store import TaskJournal
ready = os.path.join(os.environ['JOURNAL_READY_DIR'], os.environ['JOURNAL_LABEL'])
open(ready, 'w').close()
while not os.path.exists(os.environ['JOURNAL_GO_FILE']):
    time.sleep(.01)
journal = TaskJournal(os.environ['JOURNAL_PATH'])
result = journal.accept(os.environ['JOURNAL_REQUEST_ID'], os.environ['JOURNAL_EVENT_ID'])
print(result.record.sequence)
"""
        processes = []
        for index in (1, 2):
            env = os.environ.copy()
            env.update(
                JOURNAL_PATH=self.path,
                JOURNAL_READY_DIR=ready_dir,
                JOURNAL_GO_FILE=go_file,
                JOURNAL_LABEL=f"p{index}",
                JOURNAL_REQUEST_ID=self.request_id(),
                JOURNAL_EVENT_ID=f"EVT-{index:03d}",
                PYTHONIOENCODING="utf-8",
            )
            processes.append(subprocess.Popen(
                [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
            ))
        try:
            deadline = time.monotonic() + 15
            while len(os.listdir(ready_dir)) < 2 and time.monotonic() < deadline:
                time.sleep(.02)
            self.assertEqual(len(os.listdir(ready_dir)), 2)
            with open(go_file, "w"):
                pass
            results = [process.communicate(timeout=15) for process in processes]
            self.assertTrue(all(process.returncode == 0 for process in processes), results)
            replay = self.journal.replay()
            self.assertEqual(len(replay.records), 2)
            self.assertEqual({task.event_id for task in replay.tasks.values()}, {"EVT-001", "EVT-002"})
            self.assertEqual([record.sequence for record in replay.records], [1, 2])
        finally:
            if not os.path.exists(go_file):
                with open(go_file, "w"):
                    pass
            for process in processes:
                if process.poll() is None:
                    process.wait(timeout=10)


if __name__ == "__main__":
    unittest.main(verbosity=2)
