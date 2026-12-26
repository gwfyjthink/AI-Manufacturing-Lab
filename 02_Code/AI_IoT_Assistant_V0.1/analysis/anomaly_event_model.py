from datetime import datetime


class AnomalyEvent:

    def __init__(
        self,
        event_id,
        device_id,
        start_time,
        temperature,
        pressure,
        status,
        risk_level="Medium",
        report="",
        end_time=None,
        duration_seconds=0,
        process_status="Open",
        handling_record="",
        close_reason="",
        closed_time=None,
        processing_start_time=None,
        diagnosis_status="Pending",
        diagnosis_attempts=0,
        diagnosis_error="",
        diagnosis_updated_at=None,
        revision=1,
        diagnosis_request_id="",
        diagnosis_worker_id="",
        diagnosis_lease_until="",
        diagnosis_claim_token=0
    ):
        self.event_id = event_id
        self.device_id = device_id
        self.start_time = start_time
        self.end_time = end_time
        self.duration_seconds = duration_seconds
        self.status = status
        self.temperature = temperature
        self.pressure = pressure
        self.risk_level = risk_level
        self.report = report
        self.process_status = process_status
        self.processing_start_time = processing_start_time
        self.handling_record = handling_record
        self.close_reason = close_reason
        self.closed_time = closed_time
        self.diagnosis_status = diagnosis_status
        self.diagnosis_attempts = diagnosis_attempts
        self.diagnosis_error = diagnosis_error
        self.diagnosis_updated_at = diagnosis_updated_at
        self.revision = int(revision or 1)
        self.diagnosis_request_id = diagnosis_request_id or ""
        self.diagnosis_worker_id = diagnosis_worker_id or ""
        self.diagnosis_lease_until = diagnosis_lease_until or ""
        self.diagnosis_claim_token = int(diagnosis_claim_token or 0)

    def close(self, end_time=None, handling_record="", close_reason=""):
        if end_time is None:
            end_time = datetime.now()

        self.end_time = end_time

        start = self._to_datetime(self.start_time)
        end = self._to_datetime(self.end_time)

        self.duration_seconds = int((end - start).total_seconds())
        self.handling_record = handling_record
        self.close_reason = close_reason
        self.closed_time = end.strftime("%Y-%m-%d %H:%M:%S")
        self.process_status = "Closed"

    def update_process_status(self, new_status):
        valid_statuses = ["Open", "Processing"]

        if new_status not in valid_statuses:
            raise ValueError(
                f"Invalid process status: {new_status}. "
                "Use close_anomaly_event() to close an event."
            )

        if self.process_status == "Closed":
            raise ValueError("Closed event cannot change process status.")

        if new_status == "Processing" and self.process_status != "Processing":
            if not self.processing_start_time:
                self.processing_start_time = datetime.now().strftime(
                    "%Y-%m-%d %H:%M:%S"
                )

        self.process_status = new_status

    def update_handling_record(self, handling_record):
        self.handling_record = handling_record or ""

    def update_close_reason(self, close_reason):
        self.close_reason = close_reason or ""

    # ========================================================
    # Diagnosis Lifecycle
    # ========================================================

    def start_diagnosis(self):

        # 已经成功的事件不能重复诊断
        if self.diagnosis_status == "Success":
            raise ValueError(
                "Diagnosis already completed successfully."
            )

        # 正在诊断时，不允许重复启动
        if self.diagnosis_status == "Running":
            raise ValueError(
                "Diagnosis is already running."
            )

        # 只允许 Pending 或 Failed 状态启动
        if self.diagnosis_status not in ["Pending", "Failed"]:
            raise ValueError(
                f"Invalid diagnosis status: "
                f"{self.diagnosis_status}"
            )

        # 诊断尝试次数加 1
        self.diagnosis_attempts += 1

        # 更新诊断状态
        self.diagnosis_status = "Running"

        # 清除上一次失败原因
        self.diagnosis_error = ""

        # 更新时间
        self.diagnosis_updated_at = (
            datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        )

    def mark_diagnosis_success(self, report):

        # 只有正在执行的诊断才能标记成功
        if self.diagnosis_status != "Running":
            raise ValueError(
                "Diagnosis must be Running before success."
            )

        # 检查报告内容
        if not isinstance(report, str) or not report.strip():
            raise ValueError(
                "Diagnosis report cannot be empty."
            )

        # 保存报告
        self.report = report

        # 更新诊断状态
        self.diagnosis_status = "Success"

        # 清除错误信息
        self.diagnosis_error = ""

        # 更新时间
        self.diagnosis_updated_at = (
            datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        )

    def mark_diagnosis_failed(self, error):

        # 只有正在执行的诊断才能标记失败
        if self.diagnosis_status != "Running":
            raise ValueError(
                "Diagnosis must be Running before failure."
            )

        # 检查错误信息
        if error is None or not str(error).strip():
            raise ValueError(
                "Diagnosis error cannot be empty."
            )

        # 更新诊断状态
        self.diagnosis_status = "Failed"

        # 保存失败原因
        self.diagnosis_error = str(error)

        # 更新时间
        self.diagnosis_updated_at = (
            datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        )

    def to_dict(self):
        return {
            "event_id": self.event_id,
            "device_id": self.device_id,
            "start_time": self.start_time,
            "end_time": self.end_time,
            "duration_seconds": self.duration_seconds,
            "status": self.status,
            "temperature": self.temperature,
            "pressure": self.pressure,
            "risk_level": self.risk_level,
            "report": self.report,
            "process_status": self.process_status,
            "processing_start_time": self.processing_start_time,
            "handling_record": self.handling_record,
            "close_reason": self.close_reason,
            "closed_time": self.closed_time,
            "diagnosis_status": self.diagnosis_status,
            "diagnosis_attempts": self.diagnosis_attempts,
            "diagnosis_error": self.diagnosis_error,
            "diagnosis_updated_at": self.diagnosis_updated_at,
            "revision": self.revision,
            "diagnosis_request_id": self.diagnosis_request_id,
            "diagnosis_worker_id": self.diagnosis_worker_id,
            "diagnosis_lease_until": self.diagnosis_lease_until,
            "diagnosis_claim_token": self.diagnosis_claim_token
        }

    @staticmethod
    def _to_datetime(value):
        if isinstance(value, datetime):
            return value
        return datetime.strptime(str(value), "%Y-%m-%d %H:%M:%S")


def create_anomaly_event(event_id, device_id, temperature, pressure, status,
                         risk_level="Medium", report="", start_time=None):
    if start_time is None:
        start_time = datetime.now()
    if isinstance(start_time, datetime):
        start_time = start_time.strftime("%Y-%m-%d %H:%M:%S")

    return AnomalyEvent(
        event_id=event_id,
        device_id=device_id,
        start_time=start_time,
        temperature=temperature,
        pressure=pressure,
        status=status,
        risk_level=risk_level,
        report=report
    )


def update_process_status(event, new_status):
    event.update_process_status(new_status)
    return event


def close_anomaly_event(event, end_time=None, handling_record="", close_reason=""):
    event.close(end_time=end_time, handling_record=handling_record, close_reason=close_reason)
    return event
