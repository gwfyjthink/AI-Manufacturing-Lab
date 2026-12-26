import csv
import os
import subprocess
import sys
import tempfile
import time
import unittest
from unittest.mock import patch

from analysis import anomaly_event_repository as repository
from analysis.anomaly_event_model import AnomalyEvent


class TestEventRepositoryConcurrency(unittest.TestCase):
    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.event_file = os.path.join(self.temp_dir.name, "anomaly_events.csv")
        self.file_patch = patch.object(repository, "EVENT_FILE", self.event_file)
        self.data_patch = patch.object(repository, "DATA_DIR", self.temp_dir.name)
        self.file_patch.start()
        self.data_patch.start()

    def tearDown(self):
        self.data_patch.stop()
        self.file_patch.stop()
        self.temp_dir.cleanup()

    def row(self, fields):
        base = {
            "event_id": "EVT-CR09-001", "device_id": "CNC-TEST",
            "start_time": "2026-12-01 10:00:00", "end_time": "",
            "duration_seconds": "0", "status": "Abnormal",
            "temperature": "80.0", "pressure": "1.6", "risk_level": "High",
            "report": "report.md", "process_status": "Open",
            "processing_start_time": "", "handling_record": "initial",
            "close_reason": "", "closed_time": "", "diagnosis_status": "Pending",
            "diagnosis_attempts": "0", "diagnosis_error": "",
            "diagnosis_updated_at": "",
        }
        return {name: base.get(name, "") for name in fields}

    def write_schema(self, fields):
        with open(self.event_file, "w", newline="", encoding="utf-8-sig") as file:
            writer = csv.DictWriter(file, fieldnames=fields)
            writer.writeheader()
            writer.writerow(self.row(fields))

    def event(self):
        return AnomalyEvent(
            "EVT-CR09-001", "CNC-TEST", "2026-12-01 10:00:00", 80.0, 1.6,
            "Abnormal", handling_record="initial"
        )

    def test_15_column_csv_migrates_to_24_columns(self):
        self.write_schema(repository.LEGACY_15_FIELDNAMES)
        events = repository.load_anomaly_events()
        self.assertEqual(events[0].diagnosis_status, "Pending")
        self.assertEqual(events[0].revision, 1)
        with open(self.event_file, newline="", encoding="utf-8-sig") as file:
            self.assertEqual(csv.DictReader(file).fieldnames, repository.FIELDNAMES)

    def test_19_column_csv_migrates_and_preserves_original_fields(self):
        self.write_schema(repository.LEGACY_19_FIELDNAMES)
        events = repository.load_anomaly_events()
        self.assertEqual(events[0].handling_record, "initial")
        self.assertEqual(events[0].diagnosis_status, "Pending")
        self.assertEqual(events[0].revision, 1)
        with open(self.event_file, newline="", encoding="utf-8-sig") as file:
            row = next(csv.DictReader(file))
        self.assertEqual(row["report"], "report.md")
        self.assertEqual(row["handling_record"], "initial")
        self.assertEqual(row["diagnosis_claim_token"], "0")

    def test_24_column_csv_loads_without_rewrite(self):
        self.write_schema(repository.FIELDNAMES)
        with open(self.event_file, "rb") as file:
            before = file.read()
        events = repository.load_anomaly_events()
        self.assertEqual(events[0].revision, 1)
        self.assertEqual(events[0].diagnosis_claim_token, 0)
        with open(self.event_file, "rb") as file:
            self.assertEqual(file.read(), before)

    def test_migration_preserves_all_original_19_values(self):
        self.write_schema(repository.LEGACY_19_FIELDNAMES)
        source = self.row(repository.LEGACY_19_FIELDNAMES)
        repository.initialize_event_file()
        with open(self.event_file, newline="", encoding="utf-8-sig") as file:
            migrated = next(csv.DictReader(file))
        for name in repository.LEGACY_19_FIELDNAMES:
            self.assertEqual(migrated[name], source[name])

    def test_revision_increments_on_successful_update(self):
        event = self.event()
        repository.save_anomaly_event(event)
        event.handling_record = "updated"
        result = repository.update_event(event, expected_revision=1)
        self.assertEqual(result.status, "updated")
        self.assertEqual(result.current_revision, 2)
        self.assertEqual(repository.find_anomaly_event(event.event_id).revision, 2)

    def test_revision_conflict_rejects_stale_write(self):
        repository.save_anomaly_event(self.event())
        stale = repository.find_anomaly_event("EVT-CR09-001")
        current = repository.find_anomaly_event("EVT-CR09-001")
        current.handling_record = "winner"
        self.assertEqual(repository.update_event(current, expected_revision=1).status, "updated")
        stale.handling_record = "stale overwrite"
        result = repository.update_event(stale, expected_revision=1)
        self.assertEqual(result.status, "revision_conflict")
        self.assertEqual(result.current_revision, 2)
        self.assertEqual(repository.find_anomaly_event(stale.event_id).handling_record, "winner")

    def test_missing_event_has_distinct_result(self):
        result = repository.update_event(self.event(), expected_revision=1)
        self.assertEqual(result.status, "not_found")
        self.assertIsNone(result.event)

    def test_lock_timeout_is_explicit(self):
        ready = os.path.join(self.temp_dir.name, "lock_ready")
        release = os.path.join(self.temp_dir.name, "lock_release")
        code = f"""import os, time
from analysis import anomaly_event_repository as r
r.EVENT_FILE = {self.event_file!r}
r.DATA_DIR = {self.temp_dir.name!r}
ctx = r._repository_lock()
ctx.__enter__()
open({ready!r}, 'w').close()
while not os.path.exists({release!r}):
    time.sleep(.01)
ctx.__exit__(None, None, None)
"""
        process = subprocess.Popen([sys.executable, "-c", code], cwd=os.getcwd())
        try:
            deadline = time.monotonic() + 10
            while not os.path.exists(ready) and time.monotonic() < deadline:
                time.sleep(0.02)
            self.assertTrue(os.path.exists(ready), "lock holder did not start")
            with patch.object(repository, "LOCK_TIMEOUT_SECONDS", 0.15):
                with self.assertRaises(repository.RepositoryLockTimeout):
                    repository.load_anomaly_events()
        finally:
            open(release, "w").close()
            process.wait(timeout=10)

    def test_atomic_replace_failure_preserves_original_csv(self):
        repository.save_anomaly_event(self.event())
        with open(self.event_file, "rb") as file:
            before = file.read()
        event = repository.find_anomaly_event("EVT-CR09-001")
        event.handling_record = "must not persist"
        with patch("analysis.anomaly_event_repository.os.replace", side_effect=OSError("injected")):
            with self.assertRaises(repository.RepositoryWriteError):
                repository.update_event(event, expected_revision=1)
        with open(self.event_file, "rb") as file:
            self.assertEqual(file.read(), before)

    def test_two_process_updates_have_no_lost_update(self):
        repository.save_anomaly_event(self.event())
        ready_dir = os.path.join(self.temp_dir.name, "ready")
        os.mkdir(ready_dir)
        go_file = os.path.join(self.temp_dir.name, "go")
        script = """import os, time
from analysis import anomaly_event_repository as r
r.EVENT_FILE = os.environ['CR09_EVENT_FILE']
r.DATA_DIR = os.path.dirname(r.EVENT_FILE)
event = r.find_anomaly_event('EVT-CR09-001')
ready = os.path.join(os.environ['CR09_READY_DIR'], os.environ['CR09_LABEL'])
open(ready, 'w').close()
while not os.path.exists(os.environ['CR09_GO_FILE']):
    time.sleep(.01)
event.handling_record = os.environ['CR09_LABEL']
result = r.update_event(event, expected_revision=1)
print(result.status)
"""
        processes = []
        for label in ("p1", "p2"):
            env = os.environ.copy()
            env.update(CR09_EVENT_FILE=self.event_file, CR09_READY_DIR=ready_dir,
                       CR09_GO_FILE=go_file, CR09_LABEL=label, PYTHONIOENCODING="utf-8")
            processes.append(subprocess.Popen(
                [sys.executable, "-c", script], cwd=os.getcwd(), env=env,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True
            ))
        try:
            deadline = time.monotonic() + 15
            while len(os.listdir(ready_dir)) < 2 and time.monotonic() < deadline:
                time.sleep(0.02)
            self.assertEqual(len(os.listdir(ready_dir)), 2, "children did not reach revision barrier")
            open(go_file, "w").close()
            outputs = [process.communicate(timeout=15) for process in processes]
            statuses = [out.strip() for out, err in outputs]
            self.assertTrue(all(process.returncode == 0 for process in processes), outputs)
            self.assertCountEqual(statuses, ["updated", "revision_conflict"])
            final_event = repository.find_anomaly_event("EVT-CR09-001")
            self.assertEqual(final_event.revision, 2)
            self.assertIn(final_event.handling_record, {"p1", "p2"})
        finally:
            if not os.path.exists(go_file):
                open(go_file, "w").close()
            for process in processes:
                if process.poll() is None:
                    process.wait(timeout=10)


if __name__ == "__main__":
    unittest.main(verbosity=2)
