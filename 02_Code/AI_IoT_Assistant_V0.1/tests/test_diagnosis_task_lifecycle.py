import hashlib
import importlib
import json
import os
import sys
import tempfile
import threading
import types
import unittest
import uuid
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from datetime import datetime, timedelta, timezone
from unittest.mock import Mock, patch

from analysis import anomaly_event_repository as repository
from analysis import diagnosis_repository
from analysis.anomaly_event_model import AnomalyEvent
from analysis.diagnosis_candidate_store import (
    CandidateConflict,
    CandidateIntegrityError,
    DiagnosisCandidateStore,
)
from analysis.diagnosis_task_service import (
    DiagnosisTaskService, TaskServiceClient, TaskServiceError,
)
from analysis.diagnosis_task_store import TaskJournal


class MutableClock:
    def __init__(self, value):
        self.value = value

    def __call__(self):
        return self.value


class TestDiagnosisTaskLifecycle(unittest.TestCase):
    EVENT_ID = "EVT-CR103-PHASE2"
    START = datetime(2026, 12, 29, 8, 0, tzinfo=timezone.utc)

    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        root = self.temp.name
        self.data = os.path.join(root, "data")
        self.reports = os.path.join(root, "reports")
        os.makedirs(self.data)
        self.event_patch = patch.object(repository, "EVENT_FILE", os.path.join(self.data, "anomaly_events.csv"))
        self.data_patch = patch.object(repository, "DATA_DIR", self.data)
        self.diag_dir_patch = patch.object(diagnosis_repository, "DATA_DIR", self.data)
        self.diag_file_patch = patch.object(diagnosis_repository, "DIAGNOSIS_FILE", os.path.join(self.data, "diagnosis_results.json"))
        self.event_patch.start()
        self.data_patch.start()
        self.diag_dir_patch.start()
        self.diag_file_patch.start()
        repository.save_anomaly_event(AnomalyEvent(
            self.EVENT_ID, "CNC-TEST", "2026-12-29 07:59:00", 82.0, 1.7,
            "Abnormal", risk_level="High", handling_record="initial",
        ))
        self.journal_path = os.path.join(self.data, "tasks.jsonl")
        self.journal = TaskJournal(self.journal_path)
        self.clock = MutableClock(self.START)
        self.candidates = DiagnosisCandidateStore(
            os.path.join(self.data, "diagnosis_candidates"), self.reports
        )

    def tearDown(self):
        self.diag_file_patch.stop()
        self.diag_dir_patch.stop()
        self.data_patch.stop()
        self.event_patch.stop()
        self.temp.cleanup()

    def candidate(self, request_id, token=1, marker="same"):
        return {
            "schema_version": 1,
            "event_id": self.EVENT_ID,
            "request_id": request_id,
            "producer_claim_token": token,
            "created_at_utc": self.START.isoformat().replace("+00:00", "Z"),
            "structured_diagnosis": {
                "event_id": self.EVENT_ID, "device_id": "CNC-TEST",
                "risk_level": "High", "analysis": marker,
                "recommended_actions": ["inspect"],
            },
            "report_markdown": f"# Diagnostic report\n\n{marker}\n",
        }

    def service(self, agent=None, worker_id="worker-a"):
        return DiagnosisTaskService(
            self.journal, os.path.join(self.data, "service.lock"),
            repository=repository, candidate_store=self.candidates,
            diagnosis_publisher=diagnosis_repository.publish_task_diagnosis,
            agent=agent, worker_id=worker_id, max_workers=1,
            lease_seconds=30, renew_interval_seconds=10, clock=self.clock,
        )

    def accept_and_claim(self, request_id, service=None):
        service = service or self.service()
        self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        task = service.claim(request_id)
        self.assertEqual(task.status, "Running")
        return service, task

    def seed_candidate_ready(self, request_id, service=None):
        service, task = self.accept_and_claim(request_id, service)
        event = repository.find_anomaly_event(self.EVENT_ID)
        stored = self.candidates.save(self.candidate(request_id, event.diagnosis_claim_token))
        service._append("CandidateReady", request_id, self.EVENT_ID, {
            "candidate_ref": stored.candidate_ref,
            "candidate_sha256": stored.candidate_sha256,
            "request_id": request_id,
            "event_id": self.EVENT_ID,
            "producer_claim_token": event.diagnosis_claim_token,
        }, f"candidate-ready:{event.diagnosis_claim_token}:{stored.candidate_sha256}")
        return service, task, stored

    def test_candidate_write_hash_restart_read_idempotence_and_conflict(self):
        request_id = str(uuid.uuid4())
        envelope = self.candidate(request_id)
        first = self.candidates.save(envelope)
        second = self.candidates.save(envelope)
        self.assertEqual(first.candidate_sha256, hashlib.sha256(
            json.dumps(envelope, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode("utf-8")
        ).hexdigest())
        self.assertEqual(first.candidate_ref, second.candidate_ref)
        restarted = DiagnosisCandidateStore(os.path.join(self.data, "diagnosis_candidates"), self.reports)
        verified = restarted.read(first.candidate_ref, expected_sha256=first.candidate_sha256,
                                  expected_request_id=request_id, expected_event_id=self.EVENT_ID,
                                  expected_producer_claim_token=1)
        self.assertEqual(verified.envelope, envelope)
        with self.assertRaises(CandidateConflict):
            self.candidates.save(self.candidate(request_id, marker="different"))
        path = os.path.join(self.data, "diagnosis_candidates", *first.candidate_ref.split("/"))
        with open(path, "ab") as stream:
            stream.write(b" ")
        with self.assertRaises(CandidateIntegrityError):
            restarted.read(first.candidate_ref)

    def test_concurrent_candidate_saves_for_one_request_do_not_create_two_contents(self):
        request_id = str(uuid.uuid4())
        barrier = threading.Barrier(3)
        outcomes = []
        guard = threading.Lock()

        def save(envelope):
            barrier.wait(timeout=5)
            try:
                value = self.candidates.save(envelope)
                result = ("saved", value.candidate_sha256)
            except CandidateConflict:
                result = ("conflict", None)
            with guard:
                outcomes.append(result)

        first = threading.Thread(target=save, args=(self.candidate(request_id, marker="one"),))
        second = threading.Thread(target=save, args=(self.candidate(request_id, marker="two"),))
        first.start()
        second.start()
        barrier.wait(timeout=5)
        first.join(timeout=5)
        second.join(timeout=5)
        self.assertFalse(first.is_alive())
        self.assertFalse(second.is_alive())
        self.assertEqual(sorted(item[0] for item in outcomes), ["conflict", "saved"])
        files = list((__import__("pathlib").Path(self.data) / "diagnosis_candidates" / request_id).glob("producer-*/*.json"))
        self.assertEqual(len(files), 1)

    def test_candidate_atomic_install_failure_leaves_no_published_candidate(self):
        request_id = str(uuid.uuid4())
        envelope = self.candidate(request_id)
        with patch("analysis.diagnosis_candidate_store.os.link", side_effect=OSError("install failed")):
            with self.assertRaises(OSError):
                self.candidates.save(envelope)
        request_root = os.path.join(self.data, "diagnosis_candidates", request_id)
        json_files = []
        for current, _dirs, files in os.walk(request_root):
            json_files.extend(name for name in files if name.endswith(".json"))
        self.assertEqual(json_files, [])
        retry = self.candidates.save(envelope)
        self.assertTrue(retry.candidate_ref.endswith(".json"))

    def test_agent_candidate_entry_does_not_publish_formal_artifacts(self):
        def stub(name, **members):
            module = types.ModuleType(name)
            for key, value in members.items():
                setattr(module, key, value)
            return module
        import_stubs = {
            "ai.rag_search": stub("ai.rag_search", search_knowledge=lambda _q: {}),
            "ai.llm_assistant": stub("ai.llm_assistant", build_prompt=lambda *_a: "", ask_ai=lambda _p: "{}"),
            "ai.report_generator": stub("ai.report_generator", save_report=lambda *_a: None),
            "ai.diagnosis_parser": stub("ai.diagnosis_parser", parse_diagnosis=lambda *_a, **_k: None),
            "analysis.diagnosis_confidence": stub("analysis.diagnosis_confidence", calculate_diagnosis_confidence=lambda value: value),
            "analysis.historical_context": stub("analysis.historical_context", build_historical_context=lambda **_k: {}),
            "tools.rule_validator": stub(
                "tools.rule_validator", get_rules_by_document_ids=lambda *_a: [],
                validate_rule_document_integrity=lambda **_k: True,
                validate_document_status=lambda *_a: True,
            ),
        }
        with patch.dict(sys.modules, import_stubs):
            module = importlib.import_module("ai.diagnosis_agent")
            class Structured:
                def to_dict(self):
                    return {"event_id": self.EVENT_ID, "risk_level": "High"}
            structured = Structured()
            structured.EVENT_ID = self.EVENT_ID
            with patch.object(module, "_diagnose_impl", return_value={
                "diagnosis": structured, "analysis": "candidate markdown", "report": None,
            }) as generate, patch.object(module, "save_report") as save_report, \
                    patch.object(module, "save_diagnosis") as save_diagnosis:
                request_id = str(uuid.uuid4())
                candidate = module.diagnose_candidate(
                    {"device_id": "CNC-TEST"}, event_id=self.EVENT_ID,
                    request_id=request_id, producer_claim_token=4,
                )
                self.assertEqual(candidate["request_id"], request_id)
                self.assertEqual(candidate["producer_claim_token"], 4)
                generate.assert_called_once_with(
                    {"device_id": "CNC-TEST"}, self.EVENT_ID, persist_formal=False
                )
                save_report.assert_not_called()
                save_diagnosis.assert_not_called()

    def test_agent_candidate_lifecycle_commits_then_publishes_without_legacy_side_effects(self):
        request_id = str(uuid.uuid4())
        agent = Mock(side_effect=lambda event, **kwargs: self.candidate(
            kwargs["request_id"], kwargs["producer_claim_token"], "agent output"
        ))
        service = self.service(agent)
        self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        service._run_request(request_id)
        agent.assert_called_once()
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Success")
        self.assertEqual(event.revision, 3)
        self.assertEqual(event.diagnosis_attempts, 1)
        self.assertEqual(event.diagnosis_claim_token, 1)
        self.assertEqual(event.report, self.candidates.report_reference(
            request_id, self.candidates.find_request_candidate(request_id, 1).candidate_sha256
        ))
        self.assertTrue(os.path.isfile(os.path.join(self.reports, *event.report.split("/")[1:])))
        self.assertIsNotNone(diagnosis_repository.find_task_projection(request_id))
        self.assertEqual(service.journal.get_task(request_id).status, "ProjectionConfirmed")

    def test_loopback_accept_schedules_isolated_worker_and_returns_after_journal_accept(self):
        request_id = str(uuid.uuid4())
        published = threading.Event()
        agent = Mock(side_effect=lambda event, **kwargs: self.candidate(
            kwargs["request_id"], kwargs["producer_claim_token"], "HTTP worker"
        ))
        def publisher(event_id, request, digest, diagnosis):
            return diagnosis_repository.publish_task_diagnosis(event_id, request, digest, diagnosis)
        service = DiagnosisTaskService(
            self.journal, os.path.join(self.data, "service.lock"), port=0,
            repository=repository, candidate_store=self.candidates,
            diagnosis_publisher=publisher, agent=agent, worker_id="http-worker",
            max_workers=1, lease_seconds=30, renew_interval_seconds=10, clock=self.clock,
        )
        original_append = service._append
        def observed_append(event_type, *args, **kwargs):
            result = original_append(event_type, *args, **kwargs)
            if event_type == "ProjectionConfirmed":
                published.set()
            return result
        service._append = observed_append
        try:
            address = service.start()
            status, body = TaskServiceClient(address).accept(request_id, self.EVENT_ID, {"retry": False})
            self.assertEqual(status, 202)
            self.assertEqual(body["status"], "Accepted")
            self.assertTrue(published.wait(timeout=5))
            agent.assert_called_once()
            self.assertEqual(service.journal.get_task(request_id).status, "ProjectionConfirmed")
            self.assertEqual(address.host, "127.0.0.1")
        finally:
            service.stop()

    def test_candidate_ready_restart_adopts_candidate_without_reinvoking_agent(self):
        request_id = str(uuid.uuid4())
        service, _, stored = self.seed_candidate_ready(request_id)
        self.clock.value = self.START + timedelta(seconds=31)
        agent = Mock(side_effect=AssertionError("recovery must not call Agent"))
        restarted = self.service(agent, worker_id="worker-b")
        restarted.start_recovery()
        event = repository.find_anomaly_event(self.EVENT_ID)
        agent.assert_not_called()
        self.assertEqual(event.diagnosis_status, "Success")
        self.assertEqual(event.diagnosis_claim_token, 2)
        self.assertEqual(event.diagnosis_attempts, 1)
        self.assertEqual(event.revision, 4)
        records = restarted.journal.get_events(request_id)
        self.assertEqual(sum(record.event_type == "CandidateReady" for record in records), 1)
        self.assertEqual(restarted.journal.get_task(request_id).status, "ProjectionConfirmed")

    def test_adoption_csv_success_before_recovered_ack_survives_another_restart(self):
        request_id = str(uuid.uuid4())
        _, _, _ = self.seed_candidate_ready(request_id)
        self.clock.value += timedelta(seconds=31)
        first_recovery = self.service(worker_id="recovery-a")
        original_append = first_recovery.journal.append_transition
        def fail_recovered(event_type, **kwargs):
            if event_type == "Recovered":
                raise OSError("lost recovery acknowledgement")
            return original_append(event_type, **kwargs)
        with patch.object(first_recovery.journal, "append_transition", side_effect=fail_recovered):
            with self.assertRaises(OSError):
                first_recovery.start_recovery()
        after_adoption = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(after_adoption.diagnosis_status, "Running")
        self.assertEqual(after_adoption.diagnosis_claim_token, 2)
        self.assertEqual(first_recovery.journal.get_task(request_id).status, "RecoveryPending")
        agent = Mock(side_effect=AssertionError("durable candidate must not rerun"))
        second_recovery = self.service(agent, "recovery-b")
        second_recovery.start_recovery()
        agent.assert_not_called()
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Success")
        self.assertEqual(event.diagnosis_claim_token, 2)
        self.assertEqual(second_recovery.journal.get_task(request_id).status, "ProjectionConfirmed")

    def test_agent_ran_but_candidate_was_not_durable_restart_marks_interrupted_without_retry(self):
        request_id = str(uuid.uuid4())
        service, task = self.accept_and_claim(request_id)
        event = repository.find_anomaly_event(self.EVENT_ID)
        agent = Mock(return_value=self.candidate(request_id, 1, "generated but not durable"))
        service.agent = agent
        # SystemExit models process loss after Agent returned but before the
        # Candidate Store's atomic write can complete.
        with patch.object(service.candidate_store, "save", side_effect=SystemExit("crash window")):
            with self.assertRaises(SystemExit):
                service._execute_agent(task, event)
        agent.assert_called_once()
        self.assertIsNone(service.candidate_store.find_request_candidate(request_id, 1))
        self.assertIsNone(service._candidate_record(request_id))
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Running")
        self.clock.value += timedelta(seconds=31)
        restarted_agent = Mock(side_effect=AssertionError("Agent must not be retried after interruption"))
        restarted = self.service(restarted_agent, "worker-b")
        restarted.start_recovery()
        restarted_agent.assert_not_called()
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.diagnosis_status, "Failed")
        self.assertIn("Interrupted", current.diagnosis_error)

    def test_agent_completed_before_candidate_persistence_crash_recovers_interrupted(self):
        request_id = str(uuid.uuid4())
        service, _ = self.accept_and_claim(request_id)
        self.clock.value += timedelta(seconds=31)
        agent = Mock(side_effect=AssertionError("interrupted task must not be rerun"))
        restarted = self.service(agent, worker_id="worker-b")
        restarted.start_recovery()
        event = repository.find_anomaly_event(self.EVENT_ID)
        agent.assert_not_called()
        self.assertEqual(event.diagnosis_status, "Failed")
        self.assertIn("Interrupted", event.diagnosis_error)
        self.assertEqual(event.diagnosis_attempts, 1)
        self.assertEqual(event.revision, 3)

    def test_commit_intent_before_csv_is_retried_from_candidate_after_restart(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        original_commit = repository.commit_diagnosis
        with patch.object(repository, "commit_diagnosis", side_effect=OSError("simulated before CSV commit")):
            with self.assertRaises(OSError):
                service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Running")
        self.clock.value += timedelta(seconds=31)
        restarted = self.service(Mock(side_effect=AssertionError("Agent must not rerun")), "worker-b")
        restarted.start_recovery()
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Success")
        self.assertEqual(event.diagnosis_claim_token, 2)
        self.assertEqual(restarted.journal.get_task(request_id).status, "ProjectionConfirmed")

    def test_expired_commit_lease_adopts_candidate_then_fenced_commit_succeeds(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        self.clock.value += timedelta(seconds=31)
        task = service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(task.status, "ProjectionConfirmed")
        self.assertEqual(current.diagnosis_status, "Success")
        self.assertEqual(current.diagnosis_claim_token, 2)
        self.assertEqual(current.diagnosis_attempts, 1)
        self.assertEqual(current.revision, 4)
        self.assertEqual(sum(r.event_type == "CandidateReady" for r in service.journal.get_events(request_id)), 1)

    def test_csv_success_before_commit_confirmed_is_reconciled_and_published(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        original_append = service.journal.append_transition
        def fail_ack(event_type, **kwargs):
            if event_type == "CommitConfirmed":
                raise OSError("injected Journal ack failure")
            return original_append(event_type, **kwargs)
        with patch.object(service.journal, "append_transition", side_effect=fail_ack):
            with self.assertRaises(OSError):
                service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Success")
        self.assertEqual(event.revision, 3)
        restarted = self.service(worker_id="worker-b")
        restarted.start_recovery()
        self.assertEqual(restarted.journal.get_task(request_id).status, "ProjectionConfirmed")
        self.assertIsNotNone(diagnosis_repository.find_task_projection(request_id))

    def test_commit_confirmed_projection_failure_is_replayed_idempotently(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        failing_publisher = Mock(side_effect=OSError("diagnosis JSON unavailable"))
        service.diagnosis_publisher = failing_publisher
        with self.assertRaises(OSError):
            service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(service.journal.get_task(request_id).status, "Success")
        restarted = self.service(worker_id="worker-b")
        restarted.start_recovery()
        self.assertEqual(restarted.journal.get_task(request_id).status, "ProjectionConfirmed")
        self.assertIsNotNone(diagnosis_repository.find_task_projection(request_id))
        restarted.start_recovery()
        self.assertEqual(sum(r.event_type == "ProjectionConfirmed" for r in restarted.journal.get_events(request_id)), 1)
        report_path = os.path.join(self.reports, *repository.find_anomaly_event(self.EVENT_ID).report.split("/")[1:])
        with open(report_path, "rb") as stream:
            original_report = stream.read()
        restarted.start_recovery()
        with open(report_path, "rb") as stream:
            self.assertEqual(stream.read(), original_report)

    def test_successful_renew_extends_lease_without_changing_fencing_token_or_attempt(self):
        request_id = str(uuid.uuid4())
        service, _ = self.accept_and_claim(request_id)
        first = repository.find_anomaly_event(self.EVENT_ID)
        old_lease = first.diagnosis_lease_until
        self.clock.value += timedelta(seconds=5)
        renewed = service.renew(request_id, first.diagnosis_claim_token)
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(renewed.status, "Running")
        self.assertEqual(current.diagnosis_status, "Running")
        self.assertEqual(current.revision, first.revision + 1)
        self.assertEqual(current.diagnosis_claim_token, first.diagnosis_claim_token)
        self.assertEqual(current.diagnosis_attempts, first.diagnosis_attempts)
        self.assertGreater(current.diagnosis_lease_until, old_lease)

    def test_closed_claim_is_journal_terminal_and_does_not_increment_attempt(self):
        request_id = str(uuid.uuid4())
        event = repository.find_anomaly_event(self.EVENT_ID)
        event.process_status = "Closed"
        event.close_reason = "maintenance completed"
        event.revision += 1
        repository._atomic_write_rows([event.to_dict()])
        service = self.service()
        self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        result = service.claim(request_id)
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(result.status, "ClosedConflict")
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.diagnosis_attempts, 0)
        self.assertEqual(current.revision, event.revision)
        self.assertEqual([r.event_type for r in service.journal.get_events(request_id)],
                         ["Accepted", "ClaimIntent", "ClosedConflict"])

    def test_duplicate_accept_and_claim_replay_do_not_add_duplicate_lifecycle_records(self):
        request_id = str(uuid.uuid4())
        service = self.service()
        first = self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        replay = self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        service.claim(request_id)
        service.claim(request_id)
        records = service.journal.get_events(request_id)
        self.assertFalse(first.duplicate)
        self.assertTrue(replay.duplicate)
        self.assertEqual(sum(r.event_type == "ClaimIntent" for r in records), 1)
        self.assertEqual(sum(r.event_type == "Claimed" for r in records), 1)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_attempts, 1)

    def test_duplicate_submit_does_not_reschedule_running_request(self):
        request_id = str(uuid.uuid4())
        service, task = self.accept_and_claim(request_id)
        self.assertEqual(task.status, "Running")
        service._state = "running"
        service._executor = object()
        with patch.object(service, "_schedule") as schedule:
            duplicate = service.accept_task(request_id, self.EVENT_ID, {"retry": False})
        self.assertTrue(duplicate.duplicate)
        self.assertEqual(duplicate.task.status, "Running")
        schedule.assert_not_called()

    def test_recovered_candidate_fences_old_worker_commit_fail_and_renew(self):
        request_id = str(uuid.uuid4())
        old_service, _, _ = self.seed_candidate_ready(request_id)
        self.clock.value += timedelta(seconds=31)
        current_service = self.service(worker_id="worker-b")
        current_service.start_recovery()
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.diagnosis_status, "Success")
        self.assertEqual(current.diagnosis_claim_token, 2)
        with self.assertRaises(TaskServiceError):
            old_service.commit(request_id, 1)
        with self.assertRaises(TaskServiceError):
            old_service.fail(request_id, 1, "late", "stale worker")
        with self.assertRaises(TaskServiceError):
            old_service.renew(request_id, 1)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_claim_token, 2)

    def test_failure_intent_is_completed_after_repository_failure_recovers(self):
        request_id = str(uuid.uuid4())
        service, task = self.accept_and_claim(request_id)
        with patch.object(repository, "fail_diagnosis", side_effect=OSError("disk unavailable")):
            with self.assertRaises(OSError):
                service.fail(request_id, 1, "AgentError", "mock failure")
        self.assertEqual(service.journal.get_task(request_id).status, "FailurePending")
        restarted = self.service(worker_id="worker-b")
        restarted.start_recovery()
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Failed")
        self.assertIn("AgentError", event.diagnosis_error)
        self.assertEqual(restarted.journal.get_task(request_id).status, "Failed")

    def test_agent_failure_after_lease_expiry_uses_recovery_not_stale_fail_write(self):
        request_id = str(uuid.uuid4())
        service, _ = self.accept_and_claim(request_id)
        self.clock.value += timedelta(seconds=31)
        result = service.fail(request_id, 1, "AgentError", "failed after lease expiry")
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(result.status, "Failed")
        self.assertEqual(event.diagnosis_status, "Failed")
        self.assertIn("Interrupted", event.diagnosis_error)
        self.assertEqual(event.diagnosis_attempts, 1)
        self.assertEqual(event.revision, 3)
        self.assertEqual([r.event_type for r in service.journal.get_events(request_id)][-3:],
                         ["FailureIntent", "RecoveryIntent", "Failed"])

    def test_candidate_integrity_failure_is_quarantined_and_never_reruns_agent(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        path = os.path.join(self.data, "diagnosis_candidates", *candidate.candidate_ref.split("/"))
        with open(path, "ab") as stream:
            stream.write(b"tampered")
        agent = Mock(side_effect=AssertionError("invalid candidate must not rerun Agent"))
        service.agent = agent
        task = service.reconcile(request_id)
        current = repository.find_anomaly_event(self.EVENT_ID)
        agent.assert_not_called()
        self.assertEqual(current.diagnosis_status, "Failed")
        self.assertIn("CandidateIntegrityFailure", current.diagnosis_error)
        self.assertEqual(task.status, "Failed")
        quarantine_dir = os.path.join(self.data, "diagnosis_candidates", "quarantine")
        self.assertEqual(len([name for name in os.listdir(quarantine_dir) if name.endswith(".invalid.json")]), 1)

    def test_closed_event_rejects_old_worker_commit_fail_and_renew(self):
        request_id = str(uuid.uuid4())
        service, task, candidate = self.seed_candidate_ready(request_id)
        event = repository.find_anomaly_event(self.EVENT_ID)
        # Model a close/commit race winner at the persisted CSV boundary. The
        # ordinary Manager refuses closing Running; this fixture verifies that
        # no stale service path can overwrite a Closed row once observed.
        event.process_status = "Closed"
        event.close_reason = "verified"
        event.revision += 1
        repository._atomic_write_rows([event.to_dict()])
        self.clock.value += timedelta(seconds=1)
        commit = service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(commit.status, "ClosedConflict")
        with self.assertRaises(TaskServiceError):
            service.renew(request_id, 1)
        with self.assertRaises(TaskServiceError):
            service.fail(request_id, 1, "late", "old worker")
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.diagnosis_status, "Running")
        self.assertEqual(current.revision, event.revision)

    def test_closed_event_with_newer_claim_records_closed_conflict_for_old_commit(self):
        request_id = str(uuid.uuid4())
        service, _, candidate = self.seed_candidate_ready(request_id)
        event = repository.find_anomaly_event(self.EVENT_ID)
        event.diagnosis_claim_token = 2
        event.process_status = "Closed"
        event.close_reason = "closed after a newer claim"
        event.revision += 1
        repository._atomic_write_rows([event.to_dict()])

        result = service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)

        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(result.status, "ClosedConflict")
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.diagnosis_claim_token, 2)
        self.assertEqual(current.revision, event.revision)

    def test_closed_event_with_newer_claim_records_closed_conflict_for_old_renew(self):
        request_id = str(uuid.uuid4())
        service, _ = self.accept_and_claim(request_id)
        event = repository.find_anomaly_event(self.EVENT_ID)
        event.diagnosis_claim_token = 2
        event.process_status = "Closed"
        event.close_reason = "closed after a newer claim"
        event.revision += 1
        repository._atomic_write_rows([event.to_dict()])

        result = service.renew(request_id, 1)

        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(result.status, "ClosedConflict")
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.diagnosis_claim_token, 2)
        self.assertEqual(current.revision, event.revision)

    def test_claim_ack_failure_is_reconciled_before_first_agent_execution(self):
        request_id = str(uuid.uuid4())
        entered = threading.Event()
        agent = Mock(side_effect=lambda event, **kwargs: (
            entered.set(),
            self.candidate(kwargs["request_id"], kwargs["producer_claim_token"]),
        )[1])
        service = self.service(agent)
        self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        original_append = service._append
        fail_once = {"value": True}

        def fail_claimed(event_type, *args, **kwargs):
            if event_type == "Claimed" and fail_once["value"]:
                fail_once["value"] = False
                raise OSError("injected Claimed fsync failure")
            return original_append(event_type, *args, **kwargs)

        service._append = fail_claimed
        with self.assertRaises(OSError):
            service.claim(request_id)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Running")
        self.assertEqual(self.journal.get_task(request_id).status, "ClaimPending")
        agent.assert_not_called()

        service._append = original_append
        service._executor = ThreadPoolExecutor(max_workers=1)
        try:
            service.start_recovery()
            self.assertTrue(entered.wait(timeout=5))
            self.assertEqual(agent.call_count, 1)
            self.assertEqual(self.journal.get_task(request_id).status, "Running")
        finally:
            service._executor.shutdown(wait=True, cancel_futures=True)
            service._executor = None

    def test_candidate_ready_ack_failure_recovers_candidate_without_second_agent_call(self):
        request_id = str(uuid.uuid4())
        agent = Mock(side_effect=lambda event, **kwargs: self.candidate(
            kwargs["request_id"], kwargs["producer_claim_token"]
        ))
        service, task = self.accept_and_claim(request_id, self.service(agent))
        event = repository.find_anomaly_event(self.EVENT_ID)
        original_append = service._append
        fail_once = {"value": True}

        def fail_candidate_ready(event_type, *args, **kwargs):
            if event_type == "CandidateReady" and fail_once["value"]:
                fail_once["value"] = False
                raise OSError("injected CandidateReady fsync failure")
            return original_append(event_type, *args, **kwargs)

        service._append = fail_candidate_ready
        service._execute_agent(task, event)
        self.assertEqual(agent.call_count, 1)
        self.assertEqual(self.journal.get_task(request_id).status, "Running")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Running")

        service._append = original_append
        service.start_recovery()
        self.assertEqual(agent.call_count, 1)
        self.assertEqual(self.journal.get_task(request_id).status, "ProjectionConfirmed")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Success")

    def test_commit_intent_fsync_failure_prevents_repository_commit(self):
        request_id = str(uuid.uuid4())
        service, _task, candidate = self.seed_candidate_ready(request_id)
        before = repository.find_anomaly_event(self.EVENT_ID)
        original_append = service.journal.append_transition

        def fail_commit_intent(event_type, *args, **kwargs):
            if event_type == "CommitIntent":
                raise OSError("injected CommitIntent fsync failure")
            return original_append(event_type, *args, **kwargs)

        with patch.object(service.journal, "append_transition", side_effect=fail_commit_intent), \
                patch.object(repository, "commit_diagnosis", wraps=repository.commit_diagnosis) as commit:
            with self.assertRaises(OSError):
                service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        commit.assert_not_called()
        after = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(after.diagnosis_status, "Running")
        self.assertEqual(after.revision, before.revision)

    def test_claim_intent_fsync_failure_prevents_repository_claim(self):
        request_id = str(uuid.uuid4())
        service = self.service()
        self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
        before = repository.find_anomaly_event(self.EVENT_ID)
        with patch.object(service.journal, "append_transition",
                          side_effect=OSError("injected ClaimIntent fsync failure")), \
                patch.object(repository, "claim_diagnosis", wraps=repository.claim_diagnosis) as claim:
            with self.assertRaises(OSError):
                service.claim(request_id)
        claim.assert_not_called()
        after = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(after.diagnosis_status, "Pending")
        self.assertEqual(after.revision, before.revision)
        self.assertEqual(self.journal.get_task(request_id).status, "Accepted")

    def test_failed_ack_failure_reconciles_csv_without_repeating_fail_cas(self):
        request_id = str(uuid.uuid4())
        service, _task = self.accept_and_claim(request_id)
        original_append = service._append
        fail_once = {"value": True}

        def fail_failed_ack(event_type, *args, **kwargs):
            if event_type == "Failed" and fail_once["value"]:
                fail_once["value"] = False
                raise OSError("injected Failed ack fsync failure")
            return original_append(event_type, *args, **kwargs)

        service._append = fail_failed_ack
        with self.assertRaises(OSError):
            service.fail(request_id, 1, "AgentError", "mock failure")
        event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(event.diagnosis_status, "Failed")
        self.assertEqual(self.journal.get_task(request_id).status, "FailurePending")

        service._append = original_append
        with patch.object(repository, "fail_diagnosis",
                          side_effect=AssertionError("matching Failed CSV must only be acked")):
            reconciled = service.reconcile(request_id)
        self.assertEqual(reconciled.status, "Failed")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).revision, event.revision)
        failed = [record for record in self.journal.get_events(request_id)
                  if record.event_type == "Failed"]
        self.assertEqual(len(failed), 1)

    def test_failure_intent_closed_branch_preserves_closed_event(self):
        request_id = str(uuid.uuid4())
        service, _task = self.accept_and_claim(request_id)
        event = repository.find_anomaly_event(self.EVENT_ID)
        event.process_status = "Closed"
        event.close_reason = "closed before failure CAS"
        event.revision += 1
        repository._atomic_write_rows([event.to_dict()])

        task = service.fail(request_id, 1, "AgentError", "late failure")

        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(task.status, "ClosedConflict")
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.revision, event.revision)
        self.assertFalse(any(record.event_type == "FailureIntent"
                             for record in self.journal.get_events(request_id)))
        self.assertTrue(any(record.event_type == "ClosedConflict"
                            for record in self.journal.get_events(request_id)))

    def test_failure_intent_closed_during_repository_cas_records_closed_conflict(self):
        request_id = str(uuid.uuid4())
        service, _task = self.accept_and_claim(request_id)
        real_fail = repository.fail_diagnosis

        def close_before_fail_cas(*args, **kwargs):
            latest = repository.find_anomaly_event(self.EVENT_ID)
            latest.process_status = "Closed"
            latest.close_reason = "close won the CAS race"
            latest.revision += 1
            repository._atomic_write_rows([latest.to_dict()])
            return real_fail(*args, **kwargs)

        with patch.object(repository, "fail_diagnosis", side_effect=close_before_fail_cas):
            result = service.fail(request_id, 1, "AgentError", "late failure")
        current = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(result.status, "ClosedConflict")
        self.assertEqual(current.process_status, "Closed")
        self.assertEqual(current.diagnosis_status, "Running")
        records = self.journal.get_events(request_id)
        self.assertEqual(sum(record.event_type == "FailureIntent" for record in records), 1)
        self.assertEqual(sum(record.event_type == "ClosedConflict" for record in records), 1)
        self.assertFalse(any(record.event_type == "Failed" for record in records))

    def test_content_addressed_report_is_durable_before_csv_success_projection(self):
        request_id = str(uuid.uuid4())
        service, _task, candidate = self.seed_candidate_ready(request_id)
        report_ref = self.candidates.report_reference(request_id, candidate.candidate_sha256)
        report_path = os.path.join(self.reports, *report_ref.split("/")[1:])
        real_commit = repository.commit_diagnosis

        def assert_report_before_commit(*args, **kwargs):
            self.assertTrue(os.path.isfile(report_path))
            with open(report_path, "rb") as stream:
                self.assertEqual(stream.read(), candidate.envelope["report_markdown"].encode("utf-8"))
            return real_commit(*args, **kwargs)

        with patch.object(repository, "commit_diagnosis", side_effect=assert_report_before_commit):
            result = service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(result.status, "ProjectionConfirmed")
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).report, report_ref)

    def test_no_candidate_recovery_reuses_pending_intent_until_locked_time_expires(self):
        request_id = str(uuid.uuid4())
        service, _task = self.accept_and_claim(request_id)
        original_lease = repository.find_anomaly_event(self.EVENT_ID).diagnosis_lease_until
        lease_until = datetime.fromisoformat(original_lease.replace("Z", "+00:00"))
        self.clock.value = lease_until
        real_recover = repository.recover_expired_diagnosis
        first_call = {"value": True}

        def locked_clock_active(*args, **kwargs):
            if first_call["value"]:
                first_call["value"] = False
                self.clock.value = lease_until - timedelta(microseconds=1)
            return real_recover(*args, **kwargs)

        with patch.object(repository, "recover_expired_diagnosis", side_effect=locked_clock_active):
            pending = service.reconcile(request_id)
        self.assertEqual(pending.status, "RecoveryPending")
        intents = [record for record in self.journal.get_events(request_id)
                   if record.event_type == "RecoveryIntent"]
        self.assertEqual(len(intents), 1)
        transition_id = intents[0].transition_id
        payload = intents[0].payload

        self.clock.value = lease_until
        failed = service.reconcile(request_id)
        self.assertEqual(failed.status, "Failed")
        intents_after = [record for record in self.journal.get_events(request_id)
                         if record.event_type == "RecoveryIntent"]
        self.assertEqual(len(intents_after), 1)
        self.assertEqual(intents_after[0].transition_id, transition_id)
        self.assertEqual(intents_after[0].payload, payload)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Failed")

    def test_adoption_retry_after_unwritten_expired_attempt_increments_attempt_sequence(self):
        request_id = str(uuid.uuid4())
        service, _task, candidate = self.seed_candidate_ready(request_id)
        current = repository.find_anomaly_event(self.EVENT_ID)
        original_lease = datetime.fromisoformat(current.diagnosis_lease_until.replace("Z", "+00:00"))
        self.clock.value = original_lease
        real_adopt = repository.adopt_candidate_commit
        call_count = {"value": 0}

        def expire_first_target_lease(*args, **kwargs):
            call_count["value"] += 1
            if call_count["value"] == 1:
                self.clock.value = kwargs["lease_until"]
            return real_adopt(*args, **kwargs)

        with patch.object(repository, "adopt_candidate_commit", side_effect=expire_first_target_lease):
            result = service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(result.status, "ProjectionConfirmed")
        adoption_intents = [record for record in self.journal.get_events(request_id)
                            if record.event_type == "RecoveryIntent"
                            and record.payload.get("recovery_kind") == "candidate_adoption"]
        self.assertEqual([record.payload["attempt_seq"] for record in adoption_intents], [1, 2])
        self.assertEqual(adoption_intents[0].payload["recovery_round_id"],
                         adoption_intents[1].payload["recovery_round_id"])
        self.assertEqual(adoption_intents[1].payload["previous_transition_id"],
                         adoption_intents[0].transition_id)
        self.assertEqual(adoption_intents[1].payload["supersedes_intent_id"],
                         adoption_intents[0].transition_id)
        self.assertNotEqual(adoption_intents[0].transition_id, adoption_intents[1].transition_id)
        final_event = repository.find_anomaly_event(self.EVENT_ID)
        self.assertEqual(final_event.diagnosis_claim_token, 2)
        self.assertEqual(final_event.diagnosis_attempts, 1)

    def test_commit_pending_candidate_integrity_failure_uses_fenced_failure(self):
        request_id = str(uuid.uuid4())
        service, _task, candidate = self.seed_candidate_ready(request_id)
        with patch.object(repository, "commit_diagnosis", side_effect=OSError("CSV unavailable")):
            with self.assertRaises(OSError):
                service.commit(request_id, 1, candidate.candidate_ref, candidate.candidate_sha256)
        self.assertEqual(self.journal.get_task(request_id).status, "CommitPending")
        candidate_path = os.path.join(
            self.data, "diagnosis_candidates", *candidate.candidate_ref.split("/")
        )
        with open(candidate_path, "ab") as stream:
            stream.write(b"tamper")

        failed = service.reconcile(request_id)
        current = repository.find_anomaly_event(self.EVENT_ID)
        failure_intents = [record for record in self.journal.get_events(request_id)
                           if record.event_type == "FailureIntent"]
        self.assertEqual(failed.status, "Failed")
        self.assertEqual(len(failure_intents), 1)
        self.assertEqual(failure_intents[0].payload["error_code"], "CandidateIntegrityFailure")
        self.assertEqual(current.diagnosis_status, "Failed")
        self.assertEqual(current.diagnosis_attempts, 1)

    def test_journal_and_repository_file_locks_are_not_nested(self):
        request_id = str(uuid.uuid4())
        service = self.service(Mock(side_effect=lambda event, **kwargs: self.candidate(
            kwargs["request_id"], kwargs["producer_claim_token"]
        )))
        journal_held = {"value": False}
        repo_held = {"value": False}
        original_journal_lock = service.journal._locked
        original_repo_lock = repository._repository_lock

        @contextmanager
        def journal_lock():
            if repo_held["value"]:
                raise AssertionError("Journal lock acquired while Repository lock is held")
            with original_journal_lock():
                journal_held["value"] = True
                try:
                    yield
                finally:
                    journal_held["value"] = False

        @contextmanager
        def repo_lock():
            if journal_held["value"]:
                raise AssertionError("Repository lock acquired while Journal lock is held")
            with original_repo_lock():
                repo_held["value"] = True
                try:
                    yield
                finally:
                    repo_held["value"] = False

        with patch.object(service.journal, "_locked", new=journal_lock), \
                patch.object(repository, "_repository_lock", new=repo_lock):
            self.journal.accept(request_id, self.EVENT_ID, {"retry": False})
            service._run_request(request_id)
        self.assertEqual(repository.find_anomaly_event(self.EVENT_ID).diagnosis_status, "Success")


if __name__ == "__main__":
    unittest.main()
