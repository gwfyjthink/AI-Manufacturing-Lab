# CR-10：Diagnosis Task Service 实施前分析与计划

**状态：实施前设计。** 本文只分析现状并规划 CR-10；未实施 Task Service，也未修改 Python 代码。

## 1. 架构结论

推荐在单台 Windows 主机上运行**一个独立的 Diagnosis Task Service 进程**。该进程独占诊断任务调度、固定大小线程池、DiagnosisManager/Agent、RAG 模型生命周期和启动恢复。Dashboard 与 Collector 不各自创建 Task Service，而通过绑定 `127.0.0.1` 的轻量本机 API 调用它。API 使用标准库 HTTP，配合本机随机访问令牌、服务单实例锁和有界请求体；端口不能绑定到外部网卡。

初始线程池固定为 **1 个 worker**，任务队列有界。当前 RAG 使用同一进程级 SentenceTransformer 和 Chroma collection；单 worker 先避免共享模型并发调用的不确定性及额外模型副本。完成慢请求、内存和线程安全验证后，才可调整为 2 个或更多 worker。LLM HTTP timeout 目前为 120 秒，但这不等于端到端最大运行时长；租约需按 Agent/RAG 总耗时实测配置。

Task Service 是唯一诊断执行者；Collector 与 Dashboard 只提交任务、查询状态和展示结果。服务不可用时调用方返回清晰的 `ServiceUnavailable`，不回退到本地直接调用 Agent，避免出现两个执行面。

## 2. 当前代码事实与边界

| 区域 | 当前实现 | CR-10 影响 |
|---|---|---|
| Event 数据模型 | `analysis/anomaly_event_model.py::AnomalyEvent` 已有 `revision`、`diagnosis_request_id`、`diagnosis_worker_id`、`diagnosis_lease_until`、`diagnosis_claim_token`；claim token 默认 0。 | 字段已可承载当前 claim，但每个 Event 只保存最近/当前请求，不能单独提供完整请求历史。 |
| Repository | `analysis/anomaly_event_repository.py::update_event(event, *, expected_revision)` 返回 `UpdateResult(status=updated/revision_conflict/not_found, event, expected_revision, current_revision)`；CSV 更新由 sidecar lock 保护读、比较、修改、原子写。`update_anomaly_event()` 仍是兼容布尔接口。 | 必须新增 claim/renew/commit/fail/expired-recovery 的原子接口；任务代码不能用旧 bool 接口实现 claim。 |
| DiagnosisManager | `analysis/diagnosis_manager.py::DiagnosisManager.__init__()` 初始化实例级 `running_event_ids` 和 Lock，并立即调用 `recover_interrupted_diagnoses()`。`run_diagnosis()` 同步执行 Pending/Failed→Running、Agent、结果校验、Success/Failed 写入；`retry_diagnosis()` 调用 `run_diagnosis()`。 | 当前防重只覆盖同一实例；构造即恢复不适合 Dashboard Session；同步调用会阻塞 Collector。需要改成已认领任务执行器，不由其再次认领或自行恢复。 |
| DiagnosisManager 错误保护 | `run_diagnosis()` 异常分支重读 CSV；已提交 Success 不降级，Closed 不回退，当前仍 Running 才尝试 Failed。 | CR-04 的状态保护必须保留，并改成校验 request ID、claim token 和 revision 后提交。 |
| Collector | `sensors/data_collector.py::main()` 创建自己的 AnomalyEventManager 和 DiagnosisManager；检测新 Event 后在采集循环里同步调用 `run_diagnosis()`。Collector 文件顶部直接导入 DiagnosisManager。 | 当前一次慢诊断会阻塞下一轮采集；Collector 进程还会导入 Agent/RAG。切换后 Collector 只调用本机 Task Client，不加载 RAG 或执行 Agent。 |
| Dashboard | `app.py` 顶层脚本随 Streamlit rerun 重跑；只在 `st.session_state` 放置当前会话的 AnomalyEventManager。事件详情通过 `display_structured_diagnosis()` 显示结构化结果，通过报告路径读取 Markdown。事件操作开始处理/关闭走 Manager helper。当前没有通过 Task Service 启动/重试诊断的操作。 | 不得在 Session 或 rerun 中创建服务、线程池、DiagnosisManager 或触发恢复；加入 submit/retry 和 Task Service 状态展示。 |
| RAG | `ai/rag_search.py` 模块导入时创建 SentenceTransformer、PersistentClient 和 collection，并打印知识数量。 | 只能由单一 Service 进程导入并持有；Dashboard/Collector 不应导入 `diagnosis_agent` 或 `diagnosis_manager`。 |
| LLM | `ai/llm_assistant.py::load_dotenv()` 仍在导入时运行；OpenAI Client 由 `_get_client()` 延迟创建，`ask_ai()` 才调用 DeepSeek，timeout=120 秒。 | 延迟客户端行为可复用；Key 错误由 Task Service 记录并反馈，不应发生在页面模块导入阶段。 |
| Agent 与产物 | `ai/diagnosis_agent.py::diagnose()` 调 RAG、LLM、Parser 后调用 `save_report()` 和 `save_diagnosis()`，之后返回 analysis/report/diagnosis。报告在 `ai/report_generator.py` 写入 `reports/`；结构化结果由 `analysis/diagnosis_repository.py` 更新 `data/diagnosis_results.json`，按 event_id 覆盖。 | Agent 当前有持久化副作用，先产物后 Event Success。必须拆分候选生成和发布/归档，避免 Closed Event 被写入新诊断，且需可恢复部分完成的产物。 |

当前重要缺口：CR-09 有 revision 和字段，但还没有 `claim_diagnosis`、`renew_diagnosis_lease`、`commit_diagnosis` 等原子接口；CR-10 尚无任务服务、任务历史存储或跨进程调用接口。

## 3. 目标调用架构

```mermaid
flowchart LR
    UI[Dashboard / Streamlit Session] --> Client[DiagnosisTaskClient]
    Col[Collector] --> Client
    Client -->|loopback HTTP + request_id| API[Diagnosis Task Service API]
    API --> Store[Task Request Journal]
    API --> Svc[Task Service / bounded queue]
    Svc --> Repo[Event Repository / CSV lock + revision CAS]
    Svc --> Pool[Fixed worker pool: initially 1]
    Pool --> DM[Diagnosis execution adapter]
    DM --> Agent[Candidate diagnosis]
    Agent --> RAG[RAG singleton]
    Agent --> LLM[Lazy DeepSeek client]
    Svc --> Artifacts[Request-scoped report/diagnosis artifacts]
    Svc --> Repo
    UI -->|get_status| API
```

只有 Task Service 进程可以启动诊断、调用 Agent、执行恢复或维护 worker lease。Repository sidecar lock 仍是 CSV 读改写事务的并发边界；Service 单实例锁用于避免同机启动两个调度进程，两把锁职责不同。

## 4. Task Service 接口契约

所有接口返回结构化 `TaskResult`，字段至少包含 `status`、`event_id`、`request_id`、`claim_token`、`attempts`、`revision`、`error`、`diagnosis_updated_at`。HTTP 层只序列化结果，不承载业务状态校验。

| 接口 | 建议签名 | 行为与规则 |
|---|---|---|
| `submit(event_id)` | `submit(event_id, request_id=None) -> TaskResult` | 调用方应为一次用户/Collector 逻辑请求生成 UUID，并跨 Streamlit rerun 重用；若未传入，由 Client 生成并在同次交互重用。Task Journal 先登记 request ID 和 event ID；随后排队。重复 request ID 返回同一请求状态，不重复建任务。同一 request ID 若被用于另一个 event_id，返回 `IdempotencyKeyConflict`，不得重新绑定。Event 为 Closed/Success 时拒绝；Running 时返回当前任务/AlreadyRunning。 |
| `retry(event_id)` | `retry(event_id, request_id=None) -> TaskResult` | 只允许 Failed 且 attempts < 3；每次明确重试使用新的 UUID。重放同一 retry UUID仍返回已有请求。同一 request ID 不得绑定另一 Event。Pending/Running/Success/Closed/达到上限时明确拒绝。 |
| `claim(request_id)` | `claim(request_id) -> ClaimResult` | Worker 启动处理前调用。由 Journal 取得 event_id，再对当前 CSV Event 执行原子 claim；只允许 Pending 或符合 retry 规则的 Failed。claim 成功时同时设 Running、request/worker/lease，attempts +1、claim_token +1、revision +1。只有 claim 成功才进入 Agent。 |
| `renew(request_id, claim_token)` | `renew(request_id, claim_token) -> TaskResult` | Service 内部 lease keeper 使用；从当前 Event 获取受控的 expected revision，Repository 在锁内验证 Running、request ID、token、worker ID 和 lease。成功只延长 lease 并 revision +1，token 不变；返回新 revision。失败即失去提交资格。 |
| `commit(request_id, claim_token, expected_revision)` | `commit(request_id, claim_token, expected_revision, candidate_result) -> TaskResult` | `candidate_result` 是完成诊断必须提供的实际结果参数。只允许 Event 仍为 Running，且 request ID、claim token、revision 全匹配时提交 Success。成功写诊断字段/报告引用、清除 worker/lease、revision +1。Closed、过期、token 不符和 revision 冲突均拒绝。 |
| `get_status(request_id)` | `get_status(request_id) -> DiagnosisStatus` | 从 Task Journal 查该请求，再与 Event CSV 当前态核对；返回 request 状态、Event 状态、attempts、error、updated_at、revision、token、worker、lease 和产物发布状态。旧 request 被新 retry 取代时仍能返回 Superseded/终态摘要。 |
| `start_recovery()` | `start_recovery() -> RecoveryResult` | 只在 Service 完成单实例锁取得和 RAG 初始化后调用一次；之后按固定周期扫描过期任务。不得从 Streamlit rerun 或 Collector 每次循环调用。 |

### 4.1 Request ID 持久化与任务 Journal

Event 的 24 列只保存一个当前/最近 `diagnosis_request_id`。若只查 CSV，新 retry 覆盖 request ID 后将无法查询旧 request，也无法在服务重启后完整实现“同一个 request ID 始终幂等”。建议新增 `analysis/diagnosis_task_store.py`，使用 `data/diagnosis_task_events.jsonl` 作为追加式任务事件日志，记录 `Accepted / Claimed / Renewed / CandidateReady / Committed / Failed / Recovered / Superseded`。每条包含 request_id、event_id、时间、attempt/token/revision 和错误摘要；不复制报告正文和敏感 Key。

**Task Journal 是诊断任务生命周期的权威数据源**：request 接受、claim、续租、候选结果、提交意图、完成、失败、回收和幂等历史均以 Journal 中 fsync 成功的记录为准。**Event CSV 是 Event 业务字段以及诊断状态/诊断信息的同步投影**；CSV revision 仍是每次投影写入的并发版本，CSV `process_status=Closed` 是不可覆盖的 Event 终态约束。Journal 不替代 Event Manager 的工程师处理/关闭规则；诊断任务不得把 CSV 从 Closed 改回活动状态。

建议新增 `analysis/diagnosis_task_store.py`，以 `data/diagnosis_task_events.jsonl` 追加记录 `Accepted / ClaimIntent / Claimed / RenewIntent / Renewed / CandidateReady / CommitIntent / Committed / FailureIntent / Failed / RecoveryIntent / Recovered / ClosedConflict / Superseded`。每条记录包含 transition_id、request_id、event_id、UTC 时间、前后任务状态、attempt/token、expected/projected revision、worker/lease、候选产物引用和错误摘要；不复制 API Key。Journal 写入需独立 sidecar 锁、append+flush+fsync、损坏尾行检测；格式错误的中间记录必须停止并报警，不能静默当空文件。

两份文件不具有跨文件原子事务，统一按“先写 Journal 意图并 fsync → 再用 Repository CAS 更新 CSV 投影 → 再写 Journal 投影确认并 fsync”处理。Journal intent 是可恢复的任务状态；CSV 写入成功但 Journal 确认失败时，重启对账并补写确认，不能重跑 Agent。Journal 写成功而 CSV 投影失败时，保留 intent 并重试投影；在 Running/Claimed 投影尚未确认前不得开始 Agent。Repository 需要按当前 CSV 最新行只合并诊断字段，保留同时发生的 handling/Closed 等字段，并在锁内重新校验 revision/request/token/status。

### 4.1.1 标准一致性处理流程

1. **接受请求**：Journal 追加并 fsync `Accepted(request_id,event_id)`；完成前 API 不能返回已接受。相同 request ID 读取既有 Journal 记录并返回原状态。
2. **认领任务**：Journal 先 fsync `ClaimIntent`（包含预计 claim token、worker、lease 和前置状态），Repository 再用 expected revision 原子投影 Running、attempt +1、token +1、revision +1。Repository 成功后 Journal fsync `Claimed`；只有 `Claimed` ack 成功才调用 Agent。
3. **生成候选**：Agent 对一个有效 claim 最多执行一次。candidate 使用 request-scoped 持久路径；Journal fsync `CandidateReady`。若进程在 candidate 完成后崩溃，恢复从 candidate 继续，不重新执行已完成的 Agent。
4. **提交诊断**：Journal fsync `CommitIntent`，包含候选引用/摘要及当前 claim 身份；Repository 在一个 CSV 锁事务内校验 request ID、claim token、expected revision、Running 和非 Closed，再投影 Success/报告路径并 revision +1；成功后 Journal fsync `Committed`。
5. **发布结构化结果**：`Committed` 后把 candidate 幂等发布到 Diagnosis Repository；成功则 Journal 标记 artifact 完成。失败不回滚 Event Success，重启按 Journal/CSV request ID 重放发布。
6. **处理任一写入失败**：保留最近一个已 fsync 的 Journal intent。恢复对照 CSV 是否已应用该 intent：未应用则按 expected revision/状态重试或明确冲突；已应用则仅补 Journal ack。所有步骤都不因 ack 失败重新调用 Agent。

**恢复队列不依赖内存队列。** `diagnosis_task_events.jsonl` 中 fsync 成功的非终态 request 是唯一持久化待办来源；ThreadPoolExecutor 队列只是可丢弃的执行投影。Service 启动后重放 `Accepted/Queued` 请求，先检查 CSV 及 request_id 绑定，再调用原子 claim；重复重放由 Journal 幂等键和 Repository claim 双重挡住。只有在 Journal 持久登记成功后，API 才能返回“已接受”。若队列容量已满，API 返回 `ServiceBusy`，不得只把任务放进内存队列后声称已接受。进程崩溃造成“Journal 已 Accepted、CSV 尚未 claim”时可以重新排队；“CSV 已 Running、Journal 尚未 Claimed”时按 CSV 对账，不得再创建第二个 claim。

### 4.1.2 Task Journal 与 Event CSV 一致性协议

| 写入顺序/故障点 | Journal 权威状态 | CSV 投影 | 恢复动作 |
|---|---|---|---|
| Journal `Accepted` 已 fsync，尚未 claim | Accepted/Queued | Pending 或 Failed，尚无本 request claim | 重启从 Journal 重放；在 Repository 锁内按 Event 当前状态再次验证后 claim。若当前 Closed/Success/attempts 达上限，Journal 追加拒绝终态，不运行 Agent。 |
| Journal `ClaimIntent` 已 fsync，CSV claim 写失败 | ClaimPending；包含目标 token、worker、lease 和 claim 前 revision | 仍为旧 revision/状态 | 不运行 Agent。恢复重读 CSV：若仍符合 Pending/合法 Failed 且 revision 匹配，则重试同一 claim intent；若 revision 已变，基于最新 Event 明确终结为 RevisionConflict/ClosedConflict，不能用旧快照强写。 |
| CSV Running claim 已写成功，Journal `Claimed` 确认写失败 | Journal 仍为 ClaimIntent | Running 且 request/token/worker/lease 与 intent 一致 | 不开始 Agent，直到 Journal 确认记录成功。重启核对一致后补写 Claimed，再调度任务；若 lease 先过期，则走过期恢复。 |
| Journal `CandidateReady`/`CommitIntent` 已 fsync，CSV Success 投影写失败 | CommitPending，候选结果引用完整且不可变 | 仍为 Running，或在冲突时为其他最新状态 | 不再次调用 Agent。有效 claim 下有限重试同一 CSV commit；claim 过期时由 recovery 取得新 fencing token 后只重放候选 commit。CSV 已 Closed 时追加 ClosedConflict，保持 Closed。 |
| CSV Success 投影写成功，Journal `Committed` 确认写失败 | Journal 仍为 CommitIntent | Success 且 request_id/token/诊断字段与该 intent 一致 | 重启认定 CSV 是该 intent 的已应用投影，补写 Committed；之后只发布/修复结构化诊断索引，不重跑 Agent、不降级 Success。 |
| Journal `FailureIntent` 已 fsync，CSV Failed 投影写失败 | FailurePending/Failed intent | 仍为 Running | 不重跑 Agent。重启只重放 Failed 投影；CSV 若已 Closed，则追加 ClosedConflict，保留 Closed。 |
| CSV Failed 投影成功，Journal `Failed` 确认写失败 | Journal 仍为 FailureIntent | Failed 且相同 request/token/error | 对账后补写 Failed 确认；不再次执行 Agent。 |

恢复过程必须先取 Task Service 单实例锁。Journal intent/ack 写入与 Repository 投影写入分阶段执行，两个文件锁不跨文件操作嵌套持有：先取得 Journal 锁追加并 fsync 后释放，再取得 Repository 锁投影，最后重新取得 Journal 锁追加确认。禁止 Repository 在持锁期间回调 Journal。Repository 在 CSV 锁内验证 `expected_revision`；若遇到并发工程师更新，可重读并只合并诊断字段一次或返回 conflict，绝不整体覆盖旧 Event。

诊断结果提交的最低条件：Journal 当前 request 状态允许 CommitIntent；调用携带 `request_id`、`claim_token`、`expected_revision` 和完整候选结果；CSV 当前 Event 仍为 `diagnosis_status=Running`、`process_status != Closed`，其 `diagnosis_request_id`、`diagnosis_claim_token` 与请求匹配，且 revision 等于 expected_revision。Repository 在同一 sidecar 锁内完成所有校验和 Success 投影写入。任一条件不符均返回明确 conflict/stale/closed，不写 CSV；不允许仅凭 request ID 或仅凭 revision 提交。

### 4.2 Repository 接口

CR-10 在 `analysis/anomaly_event_repository.py` 新增专用锁内操作，均返回带明确状态的不可变结果，不用 `False` 混合含义：

```text
claim_diagnosis(event_id, expected_revision, request_id,
                worker_id, lease_until, retry=False) -> ClaimResult
renew_diagnosis_lease(event_id, expected_revision, request_id,
                      claim_token, worker_id, lease_until) -> ClaimResult
commit_diagnosis(event_id, expected_revision, request_id,
                 claim_token, result_fields) -> UpdateResult
fail_diagnosis(event_id, expected_revision, request_id,
               claim_token, error) -> UpdateResult
recover_expired_diagnosis(event_id, expected_revision,
                          request_id, claim_token, now) -> UpdateResult
adopt_candidate_commit(event_id, expected_revision, request_id,
                       expired_claim_token, recovery_worker_id,
                       lease_until) -> ClaimResult
```

所有方法一次持有 CR-09 sidecar lock 完成最新行读取、ID/revision/token/status 校验、字段更新和 atomic replace。`claim` 使 revision 与 claim_token 各 +1；续租 revision +1、token 不变；成功/失败/回收 revision +1；冲突、不存在、Closed、锁超时、写失败均不递增。`claim_token` 永不重用。`adopt_candidate_commit` 仅当 Journal 有 durable CandidateReady/CommitIntent 且 CSV 仍是同一 request、旧 token 的 Running、lease 已过期时允许；它让 token 和 revision 各 +1、分配 recovery worker 与新 lease，然后只重放候选提交，不调用 Agent。可增加 `ClaimResult`，字段包括 status、event、request_id、claim_token、expected/current revision。

## 5. 生命周期、队列和进程管理

1. 启动入口取得独立的 Service 单实例锁（稳定 sidecar，持有整个进程生命周期）；已有 Service 时新实例退出。随后初始化 RAG 一次，构造 Task Store、Repository adapter 和固定大小 worker pool，再调用一次 `start_recovery()`，最后开放 loopback API。
2. Dashboard 或 Collector 提交带 request ID 的请求；API 校验基本输入、持久登记 Journal、检查有界队列容量。队列满时返回 `ServiceBusy`，不创建 Running Event。相同 ID 返回已登记状态。
3. Worker 开始执行时 `claim(request_id)`；claim CAS 成功才启动 RAG/Agent 诊断。claim 失败的 worker 不调用 AI。
4. Lease keeper 在独立协调线程周期续租，建议 interval ≤ lease duration / 3。每次成功续租更新 worker 持有的 expected revision。续租失败时设置失效标记并尽可能取消工作；无法取消的 DeepSeek 调用返回后，不允许提交。
5. 诊断调用结束后先持久保存 request-scoped candidate，再 fsync Journal `CandidateReady` 与 `CommitIntent`，然后用 `request_id + claim_token + expected_revision + Running/非 Closed 状态` CAS 写 CSV Success，最后 fsync Journal `Committed`。CSV commit 前任何步骤失败都不显示 Success；CSV commit 后 Journal ack 失败则恢复时识别对应投影并补 ack，不重复调用 Agent。Event Closed 或 token/revision 不匹配时不写 Success/Failed 覆盖状态。
6. Streamlit rerun 不创建后台服务，不调用 recovery。Session 仅保存当前请求 ID 和用户输入状态；轮询 `get_status(request_id)` 只读。Dashboard 不使用 `st.cache_resource` 保存可变调度器。对本机 Client 可轻量构造，或缓存无状态 HTTP transport；不能缓存线程池/任务状态。
7. Collector 和 Dashboard 分别作为客户端访问同一服务。二者不共享 Python 对象；单一 Service 进程和 Repository 锁提供一致性。Collector 检测异常后提交一次；由于 submit 幂等，重复观测/调用可安全返回当前请求。
8. 关闭时先停止接受新请求；未 claim 的请求保留为 Journal 中的 Accepted/Queued，重启后重放。对已 claim 的 worker 进入 draining：在 grace period 内等待其自然完成，期间 lease keeper 继续续租；排队但未运行的 Future 可取消，不改变 Event。若运行任务在 grace 到期仍未结束，Service 不得假装已经停止 worker、释放服务单实例锁或让新 Service 接管；Python 线程不能安全强杀。此时保持进程存活并显示 draining，等待 Agent/HTTP timeout 后完成，或由运维明确强制终止整个 Service 进程。强制终止会结束该进程内 worker，OS 释放单实例锁，Running Event 留在 CSV，之后由 lease 过期回收。任何关闭路径都不能先把活跃 worker 的 lease 释放给新任务，也不能仅因 shutdown 把 Running 写为 Failed。

租约时长应依据 RAG embedding、网络慢响应、诊断解析和报告阶段的 P99 总时长确定；不能只按 DeepSeek 的 120 秒 HTTP timeout 设置。系统时钟使用 UTC；服务需防护 Windows 时间跳变（过期判断单调时钟仅适合进程内，持久时间必须 UTC）。

## 6. 失败、恢复与提交规则

| 故障 | 处理与可重试性 |
|---|---|
| Worker 在 Agent 前或执行中崩溃 | Event 保持 Running 且有 lease。续租停止；lease 到期后在锁内确认 request/token/revision 仍相同，再 CAS 为 Failed，错误标明 interrupted/lease expired，worker/lease 清空。Agent 可能已经产生外部副作用，任务按新 request ID 重试，attempt 按成功 claim 计数。 |
| 租约过期后旧 Worker 恢复 | 旧 worker 的 lease keeper 或 commit 重新核验 request ID、claim token、revision。回收成功后其状态/token/revision 不匹配，提交一律 `StaleClaim`；不接受迟到结果。Python 线程无法安全强杀，fencing 是最终保护。 |
| 新旧 Worker 同时提交 | Repository sidecar lock 串行比较；只有当前 request/token/revision 对得上的一个能更新。第二个拿到 revision conflict 或 stale token；不得重试覆盖。 |
| Agent 成功，CSV Success 提交失败 | Event CSV 仍为 Running；Journal 的 CommitIntent/candidate 保留。不要在内存宣称 Success。可在相同有效 claim 下有限重试；lease 过期后旧 worker 禁止提交，Recovery 只有在原 request/token/revision 和过期状态经 Repository 校验后才能通过 `adopt_candidate_commit` 获取新 fencing token，并只提交候选，不重新调用 Agent。 |
| Agent 产生文件，但 Event commit 失败 | Agent 必须先提供候选结果，不直接覆写 event-scoped JSON。产物采用 request-scoped 不可变路径/暂存目录，任务日志标明 CandidateReady；CSV commit 成功后才把 request 结果发布为该 Event 当前诊断。未提交产物标为 orphan/quarantined，可按保留期清理；不允许删除已由 Event 引用的文件。 |
| Event 被工程师关闭后诊断完成 | Repository commit 检查 `process_status != Closed`、Running、request/token/revision。若 Closed 已先写入，拒绝 Success 和 Failed 覆盖，返回 `ClosedConflict`；记录未提交候选产物并保持 Closed。Manager/Repository 更新仍需 CR-09 revision CAS。 |
| Event Revision 冲突但 request/token 仍当前 | 默认返回 `RevisionConflict`，让 Service 重读并重新验证；可仅对安全的非冲突字段变更做有界 rebase。任何 rebase 必须基于最新 Event 合并诊断结果字段，保留 handling/close 等用户字段，并重新检查 Closed/request/token；不能复用旧 Event 快照整体覆盖。首版可选择不自动 rebase，返回冲突并进入待恢复状态。 |
| Service 重启 | 单实例锁确认前任服务进程已退出；先以 Journal 非终态记录为扫描入口，再逐条对照 CSV。Queued/Accepted 未 claim 请求重放；有效 lease 保持 Running、不重复启动 Agent；过期且无 candidate 的任务 CAS 为 Failed/Interrupted；过期但已有 durable CandidateReady/CommitIntent 的任务经 `adopt_candidate_commit` 获取新 fencing token 后只重放 commit。CSV 若显示投影已应用而 Journal ack 缺失，补 ack。每一步通过 request ID/token/revision 和投影内容确认；不能把 revision 不同但状态不相符的行强行覆盖。 |
| 结构化 JSON/报告发布失败 | 不把结构化结果标成完整发布。CSV Event 的 Success 与 report 引用如何排列要遵循下一节的阶段性发布规则；Journal 标记 `CommittedArtifactsPending`，Service 重启可幂等重放发布。不能因为 JSON 发布失败把已提交 Success 降级为 Failed（延续 CR-04）。 |

### 6.1 报告与结构化诊断的最小安全拆分

当前 `diagnose()` 在返回前已写 Markdown 和 `diagnosis_results.json`，并且 JSON 按 event_id 覆盖。CR-10 不应直接让 Task Service 使用这一完整副作用函数。最小改法是增加候选执行路径：Agent 完成 RAG/LLM/parser 后返回 analysis、结构化 diagnosis 和 report content，不触碰正式 Event 索引；既有同步路径可暂时保留兼容，但 Collector/Dashboard 生产入口必须切到 Task Service。

Task Service 使用 request_id 创建不可变候选产物（确定性路径，重复执行可覆盖同一 request 的候选版本），然后 Journal fsync `CandidateReady` 和 `CommitIntent`。候选持久化成功后才 CAS Event Success 并写 report path、request_id；CSV commit 成功后再 Journal fsync `Committed`。commit 失败时 Event 不引用候选；同一 Agent 结果只能重放提交，不再运行 Agent。commit 成功后将结构化 diagnosis 以 request_id 写入受锁保护的 Diagnosis Repository，并更新 event_id 的“当前成功诊断”投影。发布失败进入 `CommittedArtifactsPending`，启动恢复根据 Journal CommitIntent 与 CSV 的 request_id、token、Success 状态识别已应用投影，补写 Journal ack 或恢复发布；不可回退 Event Success。候选已生成而 Event Closed/claim 失效时，不更新当前 diagnosis JSON，只标记隔离产物。

如要避免 JSON 整体读改写丢失并发，还需在 `analysis/diagnosis_repository.py` 增加单机文件锁和 request_id 幂等发布；更小的替代是由唯一 Service 独占 JSON 写入，但这要先确认其他模块没有写入方。该确认应在 CR-10-B 开始前做静态调用点扫描。

## 7. 测试计划

测试不得调用真实 AI、网络或正式路径。每项测试使用 TemporaryDirectory，patch Repository EVENT_FILE/DATA_DIR、Task Journal 路径、报告目录和诊断结果路径；导入 `DiagnosisManager` 前注入只包含可调用 `search_knowledge` 的 `ai.rag_search` stub。正常状态转换使用真实 Event/Repository，不 mock 被测 Repository/Manager；只 mock Agent、时钟、HTTP transport 或故障点。

| 场景 | 注入/执行 | 验收断言 |
|---|---|---|
| 重复 submit | 同 request_id 连续提交，包含服务端重启后 | request_id 不变、Agent/claim 只发生一次，状态返回同一任务。 |
| 同 Event 并发 claim | 两 Thread 和至少两个独立 Python 子进程争抢 Pending Event | 仅一个 claim 成功；attempt、token、revision 只加一次；败方不调用 Agent。 |
| 租约续期 | 可控时钟调用 renew | lease 延长、revision +1、claim token 不变；错误 worker/request/token 被拒绝。 |
| 租约过期回收 | fake UTC clock 越过 lease，执行两次 recovery | 第一次 Running→Failed、revision +1；再次 recovery 不重复计数/覆写；回收写失败时保留原 Running。 |
| 旧 Claim Token 提交 | claim A 回收，再由请求 B claim 后让 A commit | A 返回 StaleClaim；Event 和 B 的结果字段不变。 |
| Revision 冲突 | 在 Agent 运行期间并发变更 Event revision | 旧 revision commit 被拒；最新 handling 字段不丢；未实现安全 rebase 时任务显式冲突。 |
| Event Closed 拒绝提交 | 真实 Repository 先关闭 Event，再完成 mock Agent | commit 返回 ClosedConflict；CSV 保持 Closed，报告/诊断投影不关联为当前结果。 |
| 进程重启恢复 | 子进程 claim 后退出；新 Service 使用同一 temp CSV/Journal | lease 规则到期后恢复 Failed，或重放 durable Candidate；任务不被重复执行，旧 token 不可提交。 |
| Worker 异常 | mock Agent 抛异常；另测 lease keeper 错误 | 有效 claim 失败被持久化为 Failed；错误文本可查询；Failed 写入失败则留 Running 待 recovery。 |
| Journal intent 成功、CSV 写入失败 | 在 ClaimIntent/CommitIntent 后注入 Repository `os.replace` 失败并重启 Service | Journal intent 保留；Agent 在 Running claim 投影确认前不执行，或 candidate 已存在时不重跑 Agent；恢复重试投影/候选提交，原 CSV 原子保护有效。 |
| CSV 写入成功、Journal ack 失败 | CSV claim/Success/Failed 投影成功后注入 Journal 追加失败并重启 | Journal intent 可与 CSV 的 request/token/status/revision 对上并补写 ack；Agent 调用数仍为一次，不回退已提交 Success。 |
| 诊断结果持久化失败 | 注入 CSV `os.replace` 失败与 Diagnosis JSON 发布失败 | CSV 替换失败时原文件完整且状态不伪成功；JSON 发布失败时 Success 不回退，Journal 可恢复发布。 |
| Agent 文件已生成、commit 失败 | mock candidate artifact store 成功，再注入 CAS 冲突/Closed | Event 不引用候选；Journal 标记 orphan；不覆盖已有 event JSON/report。 |
| Streamlit rerun | 两次模拟相同 session/button 请求 | Client 复用 session 中 request_id；不会启动第二个 worker 或第二次恢复。 |
| Service 单实例与 HTTP | 两个 Service 子进程启动；本机 API 调用 | 只有一个取得进程锁；非本机来源拒绝；无 token 请求拒绝；请求体大小/超时受限。 |
| Shutdown | 队列中有 pending 和 running tasks 后发关闭 | 不接受新任务；未完成 Running 不被错误标记 Success/Failed；重启按 lease 恢复。 |

这些测试证明 CSV/Journal 状态机、进程互斥和 mock Agent 流程；不能证明 DeepSeek 网络服务质量、真实 RAG 知识召回质量、真实模型线程安全、Windows 强制断电的数据完整性或现场机器硬件性能。上线演示前还需要人工批准的一次受控真实 API smoke test，单独与自动化测试隔离。

## 8. CR-10 分批实施与验收

| 批次 | 文件范围 | 工作内容 | 独立验收 |
|---|---|---|---|
| CR-10A Repository 任务原语 | 修改 `analysis/anomaly_event_repository.py`；新增 `tests/test_diagnosis_task_repository.py` | 实现 claim/renew/commit/fail/expired recovery；返回明确 Result；严格在 CR-09 sidecar lock 内更新。无调度器。 | Pending/Failed claim 规则、attempt/token/revision、冲突/Closed/不存在/写失败和子进程争抢测试通过。 |
| CR-10B Request Journal 与产物候选 | 新增 `analysis/diagnosis_task_store.py`、可能新增 `analysis/diagnosis_artifact_store.py`；修改 `ai/diagnosis_agent.py`、`ai/report_generator.py`、`analysis/diagnosis_repository.py`；新增测试 | request_id 幂等日志；Agent candidate 路径；request-scoped artifact；诊断 JSON 发布锁与可重放 finalizer。保留现有结果结构和报告显示路径兼容。 | Journal 恢复/重复请求/尾记录损坏测试；Agent 全 mock；候选和发布失败不污染正式目录，旧直接调用回归保持。 |
| CR-10C Task Service 核心 | 新增 `analysis/diagnosis_task_service.py`；调整 `analysis/diagnosis_manager.py`；新增 `tests/test_diagnosis_task_service.py` | 单实例服务，固定 worker pool、有界队列、claim-before-agent、lease keeper、状态查询、shutdown/recovery。DiagnosisManager 改为执行已 claim 的任务、保留结果校验及 CR-04 post-commit 防回退，不自动在任意构造中恢复。 | 重复 submit/retry、并发 claim、renew、worker exception、旧 token、状态查询及全部恢复故障注入通过。 |
| CR-10D 本机服务 API | 新增/修改 `analysis/diagnosis_task_server.py` 与 `analysis/diagnosis_task_client.py`，可将 server 放入 Service 模块避免多层；新增 API 测试 | `127.0.0.1` JSON API、访问令牌、单实例启动、请求校验、限流/超时和结构化错误。使用标准库，不安装依赖。 | 双进程服务启动仅一个成功；合法 Client 可提交/查询；非法 token、未知请求、服务停止和超限请求得到明确错误。 |
| CR-10E Collector/Dashboard 接入 | 修改 `sensors/data_collector.py`、`app.py`；Dashboard 测试和 Collector client 测试 | Collector 删除 DiagnosisManager/Agent 导入和同步诊断；改用 Client 并继续采集。Dashboard 增加启动/重试、Pending/Running/Success/Failed、attempt/error/update time 状态与轮询；session 保存 request ID，页面 rerun 只读查询。事件关闭仍走 CR-06 Manager/Repository 规则。 | Collector 不因慢 AI 停采；Dashboard rerun 不重复 submit；关闭 Running 规则保持；错误/冲突/ServiceUnavailable 有提示。 |
| CR-10F Windows 演示验收 | 新增启动说明/脚本（例如 `scripts/start_v02_services.ps1`），新增端到端测试；不更改业务 schema | 一次启动 Task Service，再启动 Collector/Dashboard；日志和停止流程。不得让 Dashboard 自动启动隐藏 worker。 | 临时路径端到端 mock Agent 完整闭环；另做明确授权的真实 AI smoke test；确认重启、关闭和孤儿产物恢复。 |

先完成 A，再做 B；C 依赖 A/B 的稳定结果形状；D 在 C 内部接口稳定后实现；E 依赖 D；F 最后做。CR-10A/B/C 可各自隔离验收，但在 E 完成前仍有旧同步入口并存风险，不能宣称全系统只有一个诊断执行路径。

## 9. 对既有工作的保护及主要风险

- **CR-01**：不重排 24 列 Event Schema；CR-10 不再追加任务列。旧 15/19 列迁移、原子写和 CR-09 lock 都由 Repository 继续承担。
- **CR-03**：保留 `load_dotenv()`、延迟 `_get_client()`、DeepSeek base URL/model/timeout/Prompt；仅在 Service worker 真正诊断时触发 LLM client。
- **CR-04**：所有成功/失败状态写入须走最新 CSV 状态及 CAS；Committed Success 不可被后续 exception/失败路径降级。Task Journal/Artifact 发布失败只能报告 post-commit error 和恢复，不可写回 Failed。
- **CR-06**：事件处理、关闭仍由 AnomalyEventManager/Repository 校验；Task Service 不绕过 Running 诊断禁止关闭的规则。Dashboard 只新增诊断操作和任务状态，不重复实现 Repository 逻辑。
- **CR-07**：详情读取继续通过真实 AnomalyEvent/诊断 Repository 适配，不因 Task Journal 改回字典假设。
- **CR-09**：所有 Task 专用接口仍要使用同一 sidecar lock、expected revision 和原子写；兼容布尔 wrapper 暂供旧调用方过渡，最终生产诊断入口不再使用它。

主要未决风险：HTTP loopback 的本机身份认证与 token 存储方式；CSV、Task Journal 和 JSON 三个存储之间没有跨文件事务；RAG 模型和 Chroma collection 是否安全并发（故初始单 worker）；运行中 Python 线程不可强制取消；报告与结构化 JSON 的最终一致性恢复；租约阈值需从真实慢请求测量；当前 Event 的 diagnosis attempts 上限为 3 是否将中断任务计为一次尝试，建议沿 CR-08 当前契约保持“成功 claim 即计一次”；Collector 与 Dashboard 部署/停止顺序；旧直接调用 `DiagnosisManager.run_diagnosis()` 的其他入口是否仍存在，切换前必须全仓扫描并禁止绕过 Task Service。

## 10. 本轮分析边界

源码检查覆盖 CR-08 文档、当前 CR-09 Repository/Model、DiagnosisManager、Collector、Dashboard 诊断详情与交互、RAG、Diagnosis Agent、报告生成、Diagnosis Repository 和相关隔离测试。未运行测试、Dashboard、Collector 或 Task Service；未读取正式 CSV、诊断 JSON、报告或 vector_db；未调用真实 AI。本文件是实施计划，不表示 CR-10 已经开发或验收。
