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

    def test_illegal_lifecycle_transition_is_rejected_before_append(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        with self.assertRaises(store.JournalTransitionConflict):
            self.journal.append_transition(
                "CommitIntent", request_id=request_id, event_id="EVT-001",
                transition_id=str(uuid.uuid4()), payload={"claim_token": 1},
            )
        self.assertEqual([r.event_type for r in self.journal.replay().records], ["Accepted"])

    def test_request_id_replay_with_changed_payload_is_rejected(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001", {"mode": "submit"})

        with self.assertRaises(store.IdempotencyKeyConflict):
            self.journal.accept(request_id, "EVT-001", {"mode": "retry"})

        self.assertEqual(len(self.journal.replay().records), 1)

    def test_normal_append_and_read_validates_hash_chain(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 4, "attempts": 1, "expected_revision": 1,
                "projected_revision": 2, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        candidate = self.journal.append_transition(
            "CandidateReady", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "candidate_ref": f"{request_id}/producer-4/{'a' * 64}.json",
                "candidate_sha256": "a" * 64, "producer_claim_token": 4,
            },
        )
        commit_intent = self.journal.append_transition(
            "CommitIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "request_id": request_id, "event_id": "EVT-001",
                "producer_claim_token": 4, "commit_claim_token": 4,
                "worker_id": "worker-test",
                "candidate_ref": candidate.record.payload["candidate_ref"],
                "candidate_sha256": "a" * 64, "report_ref": f"reports/diagnosis/{request_id}/{'a' * 64}.md",
                "expected_revision": 2, "projected_revision": 3,
                "diagnosis_sha256": "b" * 64,
            },
        )
        confirmed = self.journal.append_transition(
            "CommitConfirmed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                **commit_intent.record.payload, "projected_revision": 3,
                "source_intent_id": commit_intent.record.transition_id,
            },
        )
        self.journal.append_transition(
            "ProjectionConfirmed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                **commit_intent.record.payload,
                "expected_revision": 2, "projected_revision": 3,
                "source_intent_id": confirmed.record.transition_id,
            },
        )

        replay = self.journal.replay()
        self.assertEqual([record.sequence for record in replay.records], [1, 2, 3, 4, 5, 6, 7])
        self.assertEqual(replay.tasks[request_id].status, "ProjectionConfirmed")
        self.assertEqual(replay.tasks[request_id].claim_token, 4)
        self.assertEqual(replay.tasks[request_id].revision, 3)

    def test_restart_rebuilds_request_state(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 1, "attempts": 1, "expected_revision": 1,
                "projected_revision": 2, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        self.journal.append_transition(
            "CandidateReady", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "candidate_ref": f"{request_id}/producer-1/{'c' * 64}.json",
                "candidate_sha256": "c" * 64, "producer_claim_token": 1,
            },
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
            transition_id=str(uuid.uuid4()), payload={"claim_token": 1},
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
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 1, "expected_revision": 1,
                "projected_revision": 2, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        kwargs = {
            "request_id": request_id,
            "event_id": "EVT-001",
            "transition_id": str(uuid.uuid4()),
            "payload": {
                "candidate_ref": f"{request_id}/producer-1/{'d' * 64}.json",
                "candidate_sha256": "d" * 64, "producer_claim_token": 1,
            },
        }
        first = self.journal.append_transition("CandidateReady", **kwargs)
        replay = self.journal.append_transition("CandidateReady", **kwargs)

        self.assertFalse(first.duplicate)
        self.assertTrue(replay.duplicate)
        self.assertEqual(len(self.journal.replay().records), 4)

    def test_transition_id_reuse_with_changed_data_is_rejected(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 1, "expected_revision": 1,
                "projected_revision": 2, "worker_id": "worker-test",
                "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        self.journal.append_transition(
            "CandidateReady", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "candidate_ref": f"{request_id}/producer-1/{'e' * 64}.json",
                "candidate_sha256": "e" * 64, "producer_claim_token": 1,
            },
        )
        self.journal.append_transition(
            "CommitIntent", request_id=request_id, event_id="EVT-001",
            transition_id=(transition_id := str(uuid.uuid4())), payload={
                "producer_claim_token": 1, "commit_claim_token": 1,
                "candidate_ref": f"{request_id}/producer-1/{'e' * 64}.json",
                "candidate_sha256": "e" * 64, "expected_revision": 2,
                "projected_revision": 3,
                "worker_id": "worker-test",
            },
        )

        with self.assertRaises(store.JournalTransitionConflict):
            self.journal.append_transition(
                "CommitIntent", request_id=request_id, event_id="EVT-001",
                transition_id=transition_id, payload={
                    "producer_claim_token": 1, "commit_claim_token": 2,
                    "candidate_ref": f"{request_id}/producer-1/{'e' * 64}.json",
                    "candidate_sha256": "e" * 64, "expected_revision": 2,
                    "projected_revision": 3,
                    "worker_id": "worker-test",
                },
            )

    def test_invalid_ack_source_is_rejected_before_journal_append(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-a",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        with open(self.path, "rb") as stream:
            before = stream.read()
        with self.assertRaises(store.JournalCorruptionError):
            self.journal.append_transition(
                "Claimed", request_id=request_id, event_id="EVT-001",
                transition_id=str(uuid.uuid4()), payload={
                    "claim_token": 1, "worker_id": "worker-a",
                    "lease_until": "2026-12-29T08:01:00Z",
                    "expected_revision": 1, "projected_revision": 2,
                    "source_intent_id": str(uuid.uuid4()),
                },
            )
        with open(self.path, "rb") as stream:
            self.assertEqual(stream.read(), before)
        self.assertEqual(self.journal.get_task(request_id).status, "ClaimPending")
        self.assertEqual(intent.record.event_type, "ClaimIntent")

    def test_replay_rejects_two_distinct_acknowledgements_for_one_intent(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-001")
        intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-a",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        ack_payload = {
            "claim_token": 1, "worker_id": "worker-a",
            "lease_until": "2026-12-29T08:01:00Z",
            "expected_revision": 1, "projected_revision": 2,
            "source_intent_id": intent.record.transition_id,
        }
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-001",
            transition_id=str(uuid.uuid4()), payload=ack_payload,
        )
        replay = self.journal.replay()
        prior_hash = replay.records[-1].record_hash
        body = {
            "sequence": len(replay.records) + 1,
            "transition_id": str(uuid.uuid4()),
            "request_id": request_id,
            "event_id": "EVT-001",
            "event_type": "Claimed",
            "timestamp_utc": "2026-12-29T08:00:00Z",
            "payload": ack_payload,
            "previous_hash": prior_hash,
        }
        forged = {**body, "record_hash": store._record_hash(body)}
        with open(self.path, "ab") as stream:
            stream.write((store._canonical_json(forged) + "\n").encode("utf-8"))
        with self.assertRaisesRegex(store.JournalCorruptionError, "more than one distinct acknowledgement"):
            self.journal.replay()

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

    def _run_two_barrier_processes(self, script, values):
        ready_dir = os.path.join(self.temp_dir.name, "ready-" + uuid.uuid4().hex)
        os.mkdir(ready_dir)
        go_file = os.path.join(self.temp_dir.name, "go-" + uuid.uuid4().hex)
        processes = []
        for index in (1, 2):
            env = os.environ.copy()
            env.update(values)
            env.update(
                JOURNAL_READY_DIR=ready_dir,
                JOURNAL_GO_FILE=go_file,
                JOURNAL_LABEL=f"p{index}",
                PYTHONIOENCODING="utf-8",
            )
            processes.append(subprocess.Popen(
                [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
            ))
        try:
            deadline = time.monotonic() + 20
            while len(os.listdir(ready_dir)) < 2 and time.monotonic() < deadline:
                time.sleep(.02)
            self.assertEqual(len(os.listdir(ready_dir)), 2)
            with open(go_file, "w"):
                pass
            results = [process.communicate(timeout=20) for process in processes]
            self.assertTrue(all(process.returncode == 0 for process in processes), results)
            return [json.loads(stdout.strip()) for stdout, _stderr in results]
        finally:
            if not os.path.exists(go_file):
                with open(go_file, "w"):
                    pass
            for process in processes:
                if process.poll() is None:
                    process.wait(timeout=10)

    def test_two_processes_accept_same_request_id_without_duplicate_record(self):
        request_id = self.request_id()
        script = """import json, os, time
from analysis.diagnosis_task_store import TaskJournal
open(os.path.join(os.environ['JOURNAL_READY_DIR'], os.environ['JOURNAL_LABEL']), 'w').close()
while not os.path.exists(os.environ['JOURNAL_GO_FILE']): time.sleep(.01)
result = TaskJournal(os.environ['JOURNAL_PATH']).accept(
    os.environ['JOURNAL_REQUEST_ID'], 'EVT-SHARED', {'source': 'parallel-test'})
print(json.dumps({'duplicate': result.duplicate, 'sequence': result.record.sequence}))
"""
        results = self._run_two_barrier_processes(script, {
            "JOURNAL_PATH": self.path,
            "JOURNAL_REQUEST_ID": request_id,
        })
        self.assertCountEqual([item["duplicate"] for item in results], [False, True])
        self.assertEqual({item["sequence"] for item in results}, {1})
        replay = self.journal.replay()
        self.assertEqual(len(replay.records), 1)
        self.assertEqual(replay.records[0].request_id, request_id)

    def test_two_processes_append_same_transition_id_without_duplicate_record(self):
        request_id = self.request_id()
        self.journal.accept(request_id, "EVT-SHARED")
        claim_intent = self.journal.append_transition(
            "ClaimIntent", request_id=request_id, event_id="EVT-SHARED",
            transition_id=str(uuid.uuid4()), payload={
                "expected_revision": 1, "worker_id": "worker-shared",
                "lease_until": "2026-12-29T08:01:00Z",
            },
        )
        self.journal.append_transition(
            "Claimed", request_id=request_id, event_id="EVT-SHARED",
            transition_id=str(uuid.uuid4()), payload={
                "claim_token": 1, "expected_revision": 1,
                "projected_revision": 2, "worker_id": "worker-shared",
                "lease_until": "2026-12-29T08:01:00Z",
                "source_intent_id": claim_intent.record.transition_id,
            },
        )
        transition_id = str(uuid.uuid4())
        script = """import json, os, time
from analysis.diagnosis_task_store import TaskJournal
open(os.path.join(os.environ['JOURNAL_READY_DIR'], os.environ['JOURNAL_LABEL']), 'w').close()
while not os.path.exists(os.environ['JOURNAL_GO_FILE']): time.sleep(.01)
result = TaskJournal(os.environ['JOURNAL_PATH']).append_transition(
    'CandidateReady', request_id=os.environ['JOURNAL_REQUEST_ID'], event_id='EVT-SHARED',
    transition_id=os.environ['JOURNAL_TRANSITION_ID'],
    payload={'candidate_ref': os.environ['JOURNAL_REQUEST_ID'] + '/producer-1/' + 'f'*64 + '.json',
             'candidate_sha256': 'f'*64, 'producer_claim_token': 1})
print(json.dumps({'duplicate': result.duplicate, 'sequence': result.record.sequence}))
"""
        results = self._run_two_barrier_processes(script, {
            "JOURNAL_PATH": self.path,
            "JOURNAL_REQUEST_ID": request_id,
            "JOURNAL_TRANSITION_ID": transition_id,
        })
        self.assertCountEqual([item["duplicate"] for item in results], [False, True])
        self.assertEqual({item["sequence"] for item in results}, {4})
        replay = self.journal.replay()
        self.assertEqual(len(replay.records), 4)
        self.assertEqual(replay.records[3].transition_id, transition_id)

    def test_noncanonical_uuid_forms_are_rejected(self):
        request_id = "abcdefab-cdef-4abc-8def-abcdefabcdef"
        with self.assertRaises(ValueError):
            self.journal.accept(request_id.upper(), "EVT-001")

        self.journal.accept(request_id, "EVT-001")
        with self.assertRaises(ValueError):
            self.journal.append_transition(
                "CandidateReady", request_id=request_id, event_id="EVT-001",
                transition_id="abcdefab-cdef-4abc-8def-abcdefabcdef".upper(), payload={},
            )

    def test_same_request_id_racing_different_events_returns_conflict(self):
        request_id = self.request_id()
        script = """import json, os, time
from analysis.diagnosis_task_store import IdempotencyKeyConflict, TaskJournal
open(os.path.join(os.environ['JOURNAL_READY_DIR'], os.environ['JOURNAL_LABEL']), 'w').close()
while not os.path.exists(os.environ['JOURNAL_GO_FILE']): time.sleep(.01)
try:
    result = TaskJournal(os.environ['JOURNAL_PATH']).accept(
        os.environ['JOURNAL_REQUEST_ID'], os.environ['JOURNAL_EVENT_ID'])
    print(json.dumps({'status': 'accepted', 'event_id': result.task.event_id}))
except IdempotencyKeyConflict:
    print(json.dumps({'status': 'conflict'}))
"""
        events = ["EVT-A", "EVT-B"]
        ready_dir = os.path.join(self.temp_dir.name, "ready-conflict")
        os.mkdir(ready_dir)
        go_file = os.path.join(self.temp_dir.name, "go-conflict")
        processes = []
        for index, event_id in enumerate(events, start=1):
            env = os.environ.copy()
            env.update(
                JOURNAL_PATH=self.path,
                JOURNAL_REQUEST_ID=request_id,
                JOURNAL_EVENT_ID=event_id,
                JOURNAL_READY_DIR=ready_dir,
                JOURNAL_GO_FILE=go_file,
                JOURNAL_LABEL=f"p{index}",
            )
            processes.append(subprocess.Popen(
                [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
            ))
        try:
            deadline = time.monotonic() + 20
            while len(os.listdir(ready_dir)) < 2 and time.monotonic() < deadline:
                time.sleep(.02)
            self.assertEqual(len(os.listdir(ready_dir)), 2)
            with open(go_file, "w"):
                pass
            results = [process.communicate(timeout=20) for process in processes]
            self.assertTrue(all(process.returncode == 0 for process in processes), results)
            outcomes = [json.loads(stdout.strip())["status"] for stdout, _stderr in results]
            self.assertCountEqual(outcomes, ["accepted", "conflict"])
            self.assertEqual(len(self.journal.replay().records), 1)
        finally:
            if not os.path.exists(go_file):
                with open(go_file, "w"):
                    pass
            for process in processes:
                if process.poll() is None:
                    process.wait(timeout=10)


if __name__ == "__main__":
    unittest.main(verbosity=2)
