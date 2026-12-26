
import os
import tempfile
import unittest
from unittest.mock import patch

from analysis import anomaly_event_repository as repository
from analysis.anomaly_event_manager import AnomalyEventManager
from analysis.diagnosis_manager import DiagnosisManager

from datetime import datetime

class TestDiagnosisLifecycle(unittest.TestCase):

    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()

        self.event_file_patcher = patch.object(
            repository,
            "EVENT_FILE",
            os.path.join(
                self.temp_dir.name,
                "anomaly_events.csv"
            )
        )

        self.data_dir_patcher = patch.object(
            repository,
            "DATA_DIR",
            self.temp_dir.name
        )

        self.event_file_patcher.start()
        self.data_dir_patcher.start()

        self.event_manager = AnomalyEventManager()

        event = self.event_manager.process_device_status({
            "device_id": "CNC-DIAG-TEST",
            "status": "Abnormal",
            "temperature": 80.0,
            "pressure": 1.6
        })

        self.event = event
        self.event_id = event.event_id

        self.diagnosis_manager = DiagnosisManager(
            self.event_manager
        )

    def tearDown(self):
        self.event_file_patcher.stop()
        self.data_dir_patcher.stop()
        self.temp_dir.cleanup()

    def success_result(self):
        return {
            "analysis": "测试诊断结果：设备温度异常。",
            "report": "reports/CNC-DIAG-TEST_report.md",
            "event_id": self.event_id,
            "diagnosis": {
                "root_cause": "Cooling system abnormal",
                "recommendation": "检查冷却系统"
            }
        }

    def test_diagnosis_success(self):
        """D01：正常诊断成功"""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            return_value=self.success_result()
        ) as mock_diagnose:

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Success")
        self.assertEqual(result["attempts"], 1)
        mock_diagnose.assert_called_once()

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Success"
        )

        self.assertEqual(
            saved_event.report,
            "reports/CNC-DIAG-TEST_report.md"
        )

    def test_diagnosis_failure(self):
        """D02：AI 诊断异常"""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            side_effect=RuntimeError("Mock AI failure")
        ):

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Failed")
        self.assertEqual(result["attempts"], 1)

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Failed"
        )

        self.assertTrue(saved_event.diagnosis_error)

    def test_retry_after_failure(self):
        """D03：Failed 状态可以重试"""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            side_effect=[
                RuntimeError("First attempt failed"),
                self.success_result()
            ]
        ):

            first_result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

            self.assertEqual(
                first_result["status"],
                "Failed"
            )

            second_result = self.diagnosis_manager.retry_diagnosis(
                self.event_id
            )

        self.assertEqual(
            second_result["status"],
            "Success"
        )

        self.assertEqual(
            second_result["attempts"],
            2
        )

    def test_max_diagnosis_attempts(self):
        """D04：达到最大重试次数后拒绝继续诊断"""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            side_effect=RuntimeError("Mock failure")
        ) as mock_diagnose:

            first = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

            second = self.diagnosis_manager.retry_diagnosis(
                self.event_id
            )

            third = self.diagnosis_manager.retry_diagnosis(
                self.event_id
            )

            fourth = self.diagnosis_manager.retry_diagnosis(
                self.event_id
            )

        self.assertEqual(first["status"], "Failed")
        self.assertEqual(second["status"], "Failed")
        self.assertEqual(third["status"], "Failed")

        self.assertEqual(
            fourth["status"],
            "MaxAttemptsReached"
        )

        self.assertEqual(
            mock_diagnose.call_count,
            3
        )

    def test_success_cannot_run_again(self):
        """D05：Success 状态不能重复诊断"""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            return_value=self.success_result()
        ) as mock_diagnose:

            first = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

            second = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(first["status"], "Success")

        self.assertEqual(
            second["status"],
            "Success"
        )

        self.assertEqual(
            mock_diagnose.call_count,
            1
        )

    def test_running_cannot_start_again(self):
        """D06：Running 状态不能重复启动"""

        self.event.start_diagnosis()

        repository.update_anomaly_event(self.event)

        with patch(
            "analysis.diagnosis_manager.diagnose"
        ) as mock_diagnose:

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Running")
        mock_diagnose.assert_not_called()

    def test_closed_event_cannot_be_diagnosed(self):
        """D07：Closed 事件不能启动诊断"""

        self.assertTrue(
            self.event_manager.close_event(
                "CNC-DIAG-TEST",
                handling_record="测试处理",
                close_reason="测试关闭"
            )
        )

        with patch(
            "analysis.diagnosis_manager.diagnose"
        ) as mock_diagnose:

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Closed")
        mock_diagnose.assert_not_called()

    def test_recover_interrupted_diagnosis(self):
        """D08：重启后 Running 状态恢复为 Failed"""

        self.event.start_diagnosis()

        repository.update_anomaly_event(self.event)

        new_event_manager = AnomalyEventManager()

        new_diagnosis_manager = DiagnosisManager(
            new_event_manager
        )

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Failed"
        )

        self.assertIn(
            "interrupted",
            saved_event.diagnosis_error.lower()
        )

    def test_closed_running_event_is_not_recovered(self):
        """D09：Closed + Running 历史事件不应被恢复修改"""

        self.event.start_diagnosis()

        from analysis.anomaly_event_model import close_anomaly_event

        close_anomaly_event(
            self.event,
            end_time=datetime.now(),
            handling_record="测试处理",
            close_reason="测试关闭"
        )

        repository.update_anomaly_event(self.event)

        new_event_manager = AnomalyEventManager()

        DiagnosisManager(new_event_manager)

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.process_status,
            "Closed"
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Running"
        )

        self.assertNotIn(
            "CNC-DIAG-TEST",
            new_event_manager.active_events
        )

    def test_running_state_persistence_failure(self):
        """D10：诊断状态持久化失败不能错误标记 Success"""

        with patch(
            "analysis.diagnosis_manager.update_anomaly_event",
            return_value=False
        ), patch(
            "analysis.diagnosis_manager.diagnose"
        ) as mock_diagnose:

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(
            result["status"],
            "PersistenceConflict"
        )

        mock_diagnose.assert_not_called()

        self.assertEqual(
            self.event_manager.active_events[
                "CNC-DIAG-TEST"
            ].diagnosis_status,
            "Pending"
        )

    def test_missing_report_path_fails_diagnosis(self):
        """D11：缺少报告路径不能标记成功"""

        invalid_result = self.success_result()
        invalid_result["report"] = ""

        with patch(
            "analysis.diagnosis_manager.diagnose",
            return_value=invalid_result
        ):

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Failed")

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Failed"
        )

    def test_missing_structured_diagnosis_fails(self):
        """D12：缺少结构化诊断结果不能标记成功"""

        invalid_result = self.success_result()
        invalid_result["diagnosis"] = None

        with patch(
            "analysis.diagnosis_manager.diagnose",
            return_value=invalid_result
        ):

            result = self.diagnosis_manager.run_diagnosis(
                self.event_id
            )

        self.assertEqual(result["status"], "Failed")

        saved_event = repository.find_anomaly_event(
            self.event_id
        )

        self.assertEqual(
            saved_event.diagnosis_status,
            "Failed"
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
