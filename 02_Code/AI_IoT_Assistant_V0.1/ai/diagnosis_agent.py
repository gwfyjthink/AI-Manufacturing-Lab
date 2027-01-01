from ai.rag_search import search_knowledge
from datetime import datetime, timezone

from ai.llm_assistant import build_prompt, ask_ai
from ai.report_generator import save_report
from ai.diagnosis_parser import parse_diagnosis

from analysis.diagnosis_repository import save_diagnosis
from analysis.diagnosis_confidence import calculate_diagnosis_confidence
from analysis.historical_context import build_historical_context
from tools.rule_validator import (
    get_rules_by_document_ids,
    validate_rule_document_integrity,
    validate_document_status
)

def _diagnose_impl(device_info, event_id=None, *, persist_formal=True):

    device_info = dict(device_info)

    if event_id:
        device_info["event_id"] = event_id

    # =========================
    # RAG
    # =========================

    knowledge_result = search_knowledge(
        str(device_info)
    )

    knowledge_documents = knowledge_result.get(
        "documents",
        []
    )

    knowledge_ids = knowledge_result.get(
        "ids",
        []
    )

    knowledge = "\n\n".join(
        knowledge_documents
    )

    print("===== 找到规则文档 ID =====")
    print(knowledge_ids)

    print("===== 找到规则内容 =====")
    print(knowledge)

    # =========================
    # Determine expected rules
    # =========================
    # =========================
    # Knowledge Integrity
    # =========================

    print("===== Knowledge Integrity Validation =====")

    # 1. 检查文档 ID 与文档内容数量是否一致
    if (
        not isinstance(knowledge_ids, list)
        or not isinstance(knowledge_documents, list)
        or not knowledge_ids
        or len(knowledge_ids) != len(knowledge_documents)
    ):
        raise ValueError(
            "知识文档 ID 与内容不匹配，"
            "停止诊断，禁止继续生成正式报告。"
        )

    # 2. 逐篇验证知识文档完整性
    for document_id, document_content in zip(
        knowledge_ids,
        knowledge_documents
    ):

        is_valid = validate_rule_document_integrity(
            document_id=document_id,
            document_content=document_content
        )

        print(
            f"文档 ID: {document_id}, "
            f"完整性校验: {is_valid}"
        )

        if not is_valid:
            raise ValueError(
                f"知识文档完整性校验失败: {document_id}，"
                "停止诊断，禁止继续生成正式报告。"
            )

    print("===== 所有知识文档完整性校验通过 =====")

    # =========================
    # Rule Registry 状态校验
    # =========================

    for document_id in knowledge_ids:

        is_active = validate_document_status(document_id)

        print(
            f"文档 ID: {document_id}, "
            f"状态与审批校验: {is_active}"
        )

        if not is_active:
            raise ValueError(
                f"规则文档状态或审批校验失败: {document_id}，"
                "停止诊断，禁止继续生成正式报告。"
            )

    print("===== 所有规则文档状态与审批校验通过 =====")

    # =========================
    # Determine expected rules
    # =========================

    expected_rule_ids = get_rules_by_document_ids(
        knowledge_ids
    )

    print("===== 本次预期校验的业务规则 ID =====")
    print(expected_rule_ids)

    # Fail Closed：无法确定可信规则时，停止诊断
    if not expected_rule_ids:
        raise ValueError(
            "未能确定本次诊断适用的可信规则，"
            "停止诊断，禁止继续生成正式报告。"
        )
    # =========================
    # Historical Context
    # =========================

    historical_context = build_historical_context(
        device_id=device_info.get("device_id", ""),
        current_event_id=event_id,
        limit=5
    )

    historical_events = historical_context["historical_events"]
    historical_evidence = historical_context["historical_evidence"]

    print("===== 历史异常 =====")
    print(f"历史事件数量: {len(historical_events)}")

    print("===== 历史诊断 Evidence =====")

    for item in historical_evidence:
        print(item)

    # =========================
    # Prompt
    # =========================

    prompt = build_prompt(
        device_info,
        knowledge,
        historical_evidence
    )
    print("===== Prompt完成 =====")

    # =========================
    # AI
    # =========================

    result = ask_ai(prompt)

    print("===== AI原始JSON =====")
    print(result)

    # =========================
    # JSON Parse
    # =========================

    expected_risk_level = device_info.get(
        "risk_level",
        "Unknown"
    )

    diagnosis = parse_diagnosis(
        result,
        expected_risk_level=expected_risk_level,
        expected_rule_ids=expected_rule_ids
    )
    print("===== JSON解析成功 =====")

    # =========================
    # V0.3.4 Confidence
    # =========================

    diagnosis = calculate_diagnosis_confidence(
        diagnosis
    )

    print(
        f"===== Diagnosis Confidence: "
        f"{diagnosis.confidence} ====="
    )



    # =========================
    # Device information
    # =========================

    device_id = device_info.get(
        "device_id",
        "UNKNOWN_DEVICE"
    )

    risk_level = diagnosis.risk_level

    # =========================
    # Report Header
    # =========================

    report_header = f"""
# 🤖 AI Diagnosis Report

## Event Information

- **Event ID:** {event_id or "N/A"}
- **Device ID:** {device_id}
- **Temperature:** {device_info.get("temperature", "N/A")} ℃
- **Pressure:** {device_info.get("pressure", "N/A")} MPa
- **Status:** {device_info.get("status", "N/A")}
- **Risk Level:** {risk_level}
- **Diagnosis Confidence:** {diagnosis.confidence}

---
"""

    # =========================
    # Structured Report
    # =========================

    structured_report = f"""
## 1. 异常判断

{diagnosis.abnormal_judgment}

## 2. 异常因素

"""

    for item in diagnosis.abnormal_factors:

        structured_report += f"- {item}\n"

    structured_report += """
## 3. 可能原因

"""

    for item in diagnosis.possible_causes:

        structured_report += f"- {item}\n"

    structured_report += """
## 4. 证据链

"""

    for item in diagnosis.evidence:

        structured_report += f"- {item}\n"

    structured_report += f"""
## 5. 风险等级

**{diagnosis.risk_level}**

## 6. 检查项目

"""

    for item in diagnosis.inspection_items:

        structured_report += f"- {item}\n"

    structured_report += """
## 7. 建议措施

"""

    for item in diagnosis.recommended_actions:

        structured_report += f"- {item}\n"

    structured_report += """
## 8. 需要补充的数据

"""

    for item in diagnosis.missing_data:

        structured_report += f"- {item}\n"

    structured_report += f"""
## 9. 诊断分析

{diagnosis.analysis}

## 10. 诊断置信度

**{diagnosis.confidence}**
"""

    final_report = (
        report_header +
        structured_report
    )


    # =========================
    # Save Markdown Report
    # =========================

    report_file = None
    if persist_formal:
        report_file = save_report(
            device_id,
            final_report
        )

        print(
            f"📄 Markdown报告已保存: {report_file}"
        )

        # =========================
        # Save Structured Diagnosis
        # =========================

        if event_id:
            save_diagnosis(
                event_id,
                diagnosis
            )

            print(
                f"💾 AI结构化诊断已保存: {event_id}"
            )

    return {
        "analysis": final_report,
        "report": report_file,
        "event_id": event_id,
        "diagnosis": diagnosis
    }


def diagnose(device_info, event_id=None):
    """Compatibility entry point; retains the legacy formal side effects."""
    return _diagnose_impl(device_info, event_id, persist_formal=True)


def diagnose_candidate(device_info, *, event_id, request_id, producer_claim_token):
    """Generate an in-memory candidate without publishing formal artifacts.

    The Task Service must persist the returned envelope with Candidate Store
    before recording CandidateReady. This function never writes CSV, report,
    or diagnosis JSON files.
    """
    if not isinstance(request_id, str) or not request_id:
        raise ValueError("request_id must be a non-empty string.")
    if isinstance(producer_claim_token, bool) or not isinstance(producer_claim_token, int) or producer_claim_token < 1:
        raise ValueError("producer_claim_token must be a positive integer.")
    result = _diagnose_impl(device_info, event_id, persist_formal=False)
    diagnosis = result["diagnosis"]
    structured = diagnosis.to_dict() if hasattr(diagnosis, "to_dict") else dict(diagnosis)
    structured["event_id"] = str(event_id)
    return {
        "schema_version": 1,
        "event_id": str(event_id),
        "request_id": request_id,
        "producer_claim_token": producer_claim_token,
        "created_at_utc": datetime.now(timezone.utc).isoformat(timespec="microseconds").replace("+00:00", "Z"),
        "structured_diagnosis": structured,
        "report_markdown": result["analysis"],
    }
