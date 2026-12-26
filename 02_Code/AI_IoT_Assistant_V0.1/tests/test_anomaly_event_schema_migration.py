import csv
import os
import tempfile
import unittest
from unittest.mock import patch

from analysis import anomaly_event_repository as repository


class TestAnomalyEventSchemaMigration(unittest.TestCase):

    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.event_file = os.path.join(
            self.temp_dir.name,
            "anomaly_events.csv",
        )
        self.event_file_patcher = patch.object(
            repository, "EVENT_FILE", self.event_file
        )
        self.data_dir_patcher = patch.object(
            repository, "DATA_DIR", self.temp_dir.name
        )
        self.event_file_patcher.start()
        self.data_dir_patcher.start()

    def tearDown(self):
        self.data_dir_patcher.stop()
        self.event_file_patcher.stop()
        self.temp_dir.cleanup()

    @staticmethod
    def row_values(fieldnames):
        values = {
            "event_id": "EVT-TEST-001",
            "device_id": "CNC-TEST",
            "start_time": "2026-11-30 10:00:00",
            "end_time": "",
            "duration_seconds": "0",
            "status": "Abnormal",
            "temperature": "80.0",
            "pressure": "1.6",
            "risk_level": "High",
            "report": "",
            "process_status": "Open",
            "processing_start_time": "",
            "handling_record": "",
            "close_reason": "",
            "closed_time": "",
            "diagnosis_status": "Failed",
            "diagnosis_attempts": "2",
            "diagnosis_error": "test failure",
            "diagnosis_updated_at": "2026-11-30 10:01:00",
            "revision": "1",
            "diagnosis_request_id": "",
            "diagnosis_worker_id": "",
            "diagnosis_lease_until": "",
            "diagnosis_claim_token": "0",
        }
        return {field: values.get(field, "test-extra") for field in fieldnames}

    def write_csv(self, fieldnames):
        with open(
            self.event_file, "w", newline="", encoding="utf-8-sig"
        ) as csv_file:
            writer = csv.DictWriter(csv_file, fieldnames=fieldnames)
            writer.writeheader()
            writer.writerow(self.row_values(fieldnames))

    def test_current_24_column_schema_loads_without_rewrite(self):
        self.write_csv(repository.FIELDNAMES)
        with open(self.event_file, "rb") as csv_file:
            original_bytes = csv_file.read()

        events = repository.load_anomaly_events()

        self.assertEqual(len(events), 1)
        self.assertEqual(events[0].event_id, "EVT-TEST-001")
        self.assertEqual(events[0].diagnosis_status, "Failed")
        self.assertEqual(events[0].diagnosis_attempts, 2)
        self.assertEqual(events[0].diagnosis_error, "test failure")
        self.assertEqual(
            events[0].diagnosis_updated_at, "2026-11-30 10:01:00"
        )
        with open(self.event_file, "rb") as csv_file:
            self.assertEqual(csv_file.read(), original_bytes)

    def test_legacy_15_column_schema_migrates_with_defaults(self):
        legacy_fields = repository.FIELDNAMES[:15]
        self.write_csv(legacy_fields)

        events = repository.load_anomaly_events()

        self.assertEqual(len(events), 1)
        self.assertEqual(events[0].diagnosis_status, "Pending")
        self.assertEqual(events[0].diagnosis_attempts, 0)
        self.assertEqual(events[0].diagnosis_error, "")
        self.assertIsNone(events[0].diagnosis_updated_at)
        with open(
            self.event_file, "r", newline="", encoding="utf-8-sig"
        ) as csv_file:
            reader = csv.DictReader(csv_file)
            self.assertEqual(reader.fieldnames, repository.FIELDNAMES)
            migrated_rows = list(reader)
        self.assertEqual(len(migrated_rows), 1)
        self.assertEqual(migrated_rows[0]["diagnosis_status"], "Pending")
        self.assertEqual(migrated_rows[0]["diagnosis_attempts"], "0")

    def assert_rejected_without_modification(self, fieldnames):
        self.write_csv(fieldnames)
        with open(self.event_file, "rb") as csv_file:
            original_bytes = csv_file.read()

        with self.assertRaises(ValueError):
            repository.initialize_event_file()

        with open(self.event_file, "rb") as csv_file:
            self.assertEqual(csv_file.read(), original_bytes)

    def test_partial_diagnosis_columns_are_rejected(self):
        fields = repository.FIELDNAMES[:-1]
        self.assert_rejected_without_modification(fields)

    def test_reordered_columns_are_rejected(self):
        fields = list(repository.FIELDNAMES)
        fields[0], fields[1] = fields[1], fields[0]
        self.assert_rejected_without_modification(fields)

    def test_unknown_column_is_rejected(self):
        fields = list(repository.FIELDNAMES)
        fields[-1] = "unexpected_column"
        self.assert_rejected_without_modification(fields)

    def test_replace_failure_preserves_original_csv(self):
        self.write_csv(repository.FIELDNAMES[:15])
        with open(self.event_file, "rb") as csv_file:
            original_bytes = csv_file.read()

        with patch(
            "analysis.anomaly_event_repository.os.replace",
            side_effect=OSError("simulated replace failure"),
        ):
            with self.assertRaisesRegex(OSError, "simulated replace failure"):
                repository.initialize_event_file()

        with open(self.event_file, "rb") as csv_file:
            self.assertEqual(csv_file.read(), original_bytes)


if __name__ == "__main__":
    unittest.main(verbosity=2)
