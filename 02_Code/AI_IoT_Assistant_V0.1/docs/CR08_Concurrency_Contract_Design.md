# CR-08：Event 并发控制契约设计

**状态：设计稿。** 本文为 CR-09 Repository 并发保护和 CR-10 Diagnosis Task Service 定义接口与行为契约；不代表已实施。

## 1. 设计结论

V0.2 部署范围明确为**单台 Windows 主机**，允许 Dashboard 与 Collector 作为同一主机上的不同进程运行；不承诺多主机共享文件的一致性。继续使用 CSV，不立即迁移 SQLite。以稳定 sidecar lock 文件保护完整的 `Read → Revision Check → Modify → Atomic Write` 事务，并在 Event 上增加单调递增 `revision`。所有事件写入方必须经过 Repository 比较写入接口。原子 `os.replace` 继续承担防止半文件写入的职责；revision 负责检测陈旧对象；文件锁负责避免两个写者同时通过同一个版本检查。

诊断任务使用持久化 `request_id`、单调递增 `diagnosis_claim_token` 与 Running claim。相同请求 ID 的重复提交返回已有任务；不同请求 ID 不能覆盖同一 Event 的 Running 任务。完成提交必须同时匹配当前 `request_id` 和 `diagnosis_claim_token`，revision CAS 作为额外保护，防止过期 worker 在恢复或重试后覆盖新任务。DiagnosisManager 和 RAG 由一个服务进程生命周期持有，恢复逻辑只在服务启动阶段显式运行，不随 Streamlit Session 或 rerun 执行。

此建议以单台 Windows 主机为明确部署边界。若未来运行多个主机，或不接受共享文件锁和租约恢复的限制，应在 CR-09 实施前改选 SQLite 或任务服务基础设施。

## 2. 当前代码依据

| 现有事实 | 代码位置 | 并发含义 |
|---|---|---|
| `AnomalyEvent` 当前没有 revision 或诊断请求 ID 字段 | `analysis/anomaly_event_model.py:6-45, 181-204` | Repository 无法判断传入对象是不是旧快照。 |
| Repository 当前 FIELDNAMES 有 19 列 | `analysis/anomaly_event_repository.py:18-38` | 新字段需要增加 CSV Schema 兼容迁移。 |
| 写入先生成临时文件，再 `os.replace` | `analysis/anomaly_event_repository.py:45-101` | 单次写入原子，但多个读改写事务仍可互相覆盖。 |
| `update_anomaly_event()` 读整份 CSV，再按 ID 替换整条 Event | `analysis/anomaly_event_repository.py:383-425` | 旧对象能覆盖其他进程已更新的字段。 |
| 每个 `AnomalyEventManager` 独立持有 `active_events` | `analysis/anomaly_event_manager.py:17-21` | Session、采集器各自的内存不会互相更新。 |
| DiagnosisManager 锁和运行集合是实例级的 | `analysis/diagnosis_manager.py:19-30, 102-120` | 只能防止同实例重复，不能作为跨进程认领。 |
| DiagnosisManager 构造时自动把 Running 诊断恢复为 Failed | `analysis/diagnosis_manager.py:19-30, 469-515` | 不能按页面 Session 重建 Manager。 |
| Diagnosis Agent 在事件 Success 提交之前保存报告和结构化诊断 | `ai/diagnosis_agent.py:322-350`，随后由 `diagnosis_manager.py:262-284` 写 Success | CSV、JSON、Markdown 之间不是一个事务。 |
| Dashboard 的事件动作会操作前重读 CSV，但 Manager 仍按 device_id 维护映射 | `app.py:297-363, 366-448` | 可缩小陈旧窗口，不能代替比较写入。 |

## 3. Event Revision 契约

### 3.1 字段与初始值

阶段 1 增加以下 Event 字段：

| 字段 | 类型 | 含义 |
|---|---|---|
| `revision` | 正整数 | Event 每次成功变更后单调递增的版本号。 |
| `diagnosis_request_id` | 字符串或空 | 当前/最近一次被接受的诊断请求 UUID。 |
| `diagnosis_worker_id` | 字符串或空 | 当前 Running 请求的服务进程 boot ID。 |
| `diagnosis_lease_until` | UTC 时间戳或空 | Running claim 的租约到期时间；用于跨进程故障恢复。 |
| `diagnosis_claim_token` | 非负整数 | 每次成功 claim 单调递增的 fencing token；任务提交时必须匹配。 |

新事件的 `revision=1`、`diagnosis_claim_token=0`。CR-01 支持的旧 15 列与现行 19 列记录迁移到新 Schema 时，同样使用 `revision=1`、`diagnosis_claim_token=0`，诊断 request/worker/lease 字段置空。每次成功的 Event 更新都将 `revision` 恰好加 1，包括任务 claim、租约续期、诊断结果提交、状态变化与恢复标记；冲突、Event 不存在、验证失败或写入失败均不增加版本。claim 成功时额外将 `diagnosis_claim_token` 加 1；同一 claim 的租约续期不增加 token。token 在任务结束后保留，不能清零或复用。

revision 是事件整体版本，不是诊断尝试次数。任何会改变 Event 持久字段的操作，包括处理状态、处理记录、关闭、诊断 claim、诊断结果和恢复标记，都要比较并递增 revision。

### 3.2 Schema 迁移

- 明确兼容三种表头：历史 15 列、CR-01 现行 19 列、CR-09 新增 24 列。新 Schema 仅在现行 19 列后追加 5 列，不重排原字段。
- 15 列旧文件按 CR-01 规则补入原有四个诊断字段，再为五个新增字段填 `revision=1`、request/worker/lease 为空、`diagnosis_claim_token=0`。
- 19 列旧文件保留原有 19 列数据，新增字段使用同一组默认值：`revision=1`、request/worker/lease 为空、`diagnosis_claim_token=0`。
- 24 列新文件按新 Schema 正常读取。新测试明确覆盖 15、19、24 列输入及迁移后数据保留。
- 缺列、列序错误、未知列仍拒绝自动迁移；不静默猜测。
- 迁移在相同 Repository 锁内完成，写入临时文件并原子替换；迁移失败时原文件字节保持不变。
- CR-01 现有测试必须保留；其“当前 19 列”测试在 Schema 升级后成为“19 列旧格式迁移”测试，另加新格式正常读取测试，不得删除原有历史兼容断言。

### 3.3 防止旧数据覆盖新数据

调用方从 Repository 读到 revision `n` 后，只能提交 `expected_revision=n`。Repository 在锁内重新读目标 Event：若当前版本不是 `n`，拒绝写入并返回当前 Event；绝不能拿调用方的旧对象重试覆盖。调用方必须基于返回的最新 Event 重新判断业务状态，再由用户或任务策略决定重试。

## 4. Repository Conflict Contract

### 4.1 接口形状

建议接口：

```text
update_event(event, *, expected_revision) -> UpdateResult
claim_diagnosis(event_id, *, expected_revision, request_id,
                worker_id, lease_until) -> ClaimResult
renew_diagnosis_lease(event_id, *, expected_revision, request_id,
                      claim_token, worker_id, lease_until) -> ClaimResult
commit_diagnosis(event_id, *, expected_revision, request_id,
                 claim_token, result_fields) -> UpdateResult
```

`UpdateResult` 是有明确 `status` 的结果对象，不使用 `False` 表示多种含义：

```text
status: "updated" | "revision_conflict" | "not_found"
event: AnomalyEvent | None        # updated 返回写入对象；conflict 返回最新对象
expected_revision: int
current_revision: int | None
```

### 4.2 精确行为

1. 校验 Event 类型、ID 和 expected_revision；输入无效抛 `ValueError` / `TypeError`。
2. 获取 Repository 进程内线程锁及跨进程 sidecar 文件锁。
3. 在锁内初始化/迁移 Schema，并读取 CSV 最新记录。
4. Event ID 不存在：返回 `not_found`，不写文件。
5. revision 不匹配：返回 `revision_conflict` 和最新 Event，不写文件。
6. 匹配时校验合法状态转换；生成 `revision=current+1` 的完整新快照；原子写入 CSV。
7. 成功后返回 `updated` 和新 Event。
8. I/O、锁超时、Schema 损坏等基础设施错误抛出具名 Repository 异常；原始异常作为 `__cause__` 保留。不得伪装成 revision conflict。

claim 在同一锁定事务内校验状态和尝试次数，写入 Running、request_id、worker_id、lease，并将 claim_token 与 revision 各递增 1。续租及最终提交均由专用接口再次校验 request_id、claim_token、expected_revision 和当前 Running 状态。

Manager 只在 `updated` 后同步 `active_events`。冲突时 Manager 用 `current Event` 更新/移除对应映射，再返回冲突给 UI。UI 显示“事件已被其他操作更新，请刷新后重试”，不自动以旧输入覆盖。

### 4.3 锁契约

- 使用稳定的 `anomaly_events.csv.lock` sidecar 文件；锁文件不能在释放后删除，以免进程锁定不同 inode/文件对象。
- Windows 使用标准库 `msvcrt.locking` 锁定固定字节范围；另加 `threading.RLock` 处理同进程线程竞争。
- 锁必须覆盖完整的 `Read → Revision Check → Modify → Atomic Write`：在锁内读取最新 CSV、比较 expected/current revision、基于最新记录修改、生成整表、写同目录临时文件并 `os.replace`。锁释放前不得有任何剩余写入步骤；不能只在最终 `os.replace` 周围加锁。
- 设定有限等待时间；超时返回 Repository lock-timeout 异常，Dashboard 提示稍后重试。
- 所有事件写入路径必须遵守锁协议；任何绕过 Repository 的 CSV 直接写入都破坏契约。

## 5. Diagnosis Request ID 契约

### 5.1 ID 生成和重用

- 每次用户发起新的逻辑诊断请求生成 UUID4 `request_id`。
- 页面 rerun、HTTP/调用重试或同一按钮事件重放，必须复用本次 request_id；不能每次 rerun 重新生成。
- 对 Failed 事件发起一次新的人工重试，生成新的 request_id；`diagnosis_attempts` 只在成功 claim 时加一。
- request_id 全局唯一，并绑定一个 event_id；同一 request_id 不能用于不同事件。

### 5.2 Fencing token

- `diagnosis_claim_token` 是每 Event 单调递增的整数，每次成功 claim 加 1；续租不变，任务结束后保留。
- Task Service 将 `(event_id, request_id, claim_token)` 作为不可拆分的任务身份传给 worker。
- worker 的续租和最终结果提交都必须携带 request_id、claim_token 和 expected_revision；Repository 对照 CSV 最新记录验证。
- 回收/重试后的新 claim 获得更大的 token。旧 worker 即使恢复运行，也会因 token 不匹配而被拒绝；不能只校验 request_id 或只校验 revision。

### 5.3 请求状态规则

| 当前 Event 状态 | 新 request_id 行为 | 同 request_id 重放 |
|---|---|---|
| Pending | 若尝试数小于 3，允许 claim Running | 返回已有任务状态，不重复调用 Agent |
| Running，租约有效 | 不允许另一 request_id claim | 返回已有 Running 任务 |
| Running，租约过期 | 仅任务服务恢复流程可先完成租约恢复，再决定重试 | 返回恢复后的状态；不同时启动两任务 |
| Success | 拒绝新诊断；不允许覆盖成功结果 | 返回已完成结果/状态 |
| Failed，尝试数小于 3 | 仅明确重试动作允许新 request_id claim | 返回该 request_id 对应结果 |
| Failed，尝试数达到 3 | 返回 MaxAttemptsReached | 返回最终状态 |
| Closed | 拒绝 claim 和 retry | 返回 Closed |

不同 request_id 同时争抢 Pending/Failed 状态时，Repository claim 的 revision CAS 只允许一个请求成功。落败请求读取最新 Event 并返回 conflict/AlreadyRunning，不调用 Agent。

## 6. Diagnosis 状态转换与任务契约

```text
Pending ──claim──> Running ──commit result──> Success
                         └──known failure───> Failed
Failed ──retry claim (new request_id)───────> Running
Pending/Failed/Running ──engineer close─────> Closed (仅规则允许时)
Closed ──> 终态，不可启动诊断
```

- Dashboard 不直接调用 `diagnose()`；调用 Diagnosis Task Service。
- Task Service 只在 Repository claim 成功后排入 worker。
- DiagnosisManager 保留次数、结果校验、CR-04 Success 后提交保护，改为接受已 claim 的 request/expected revision，避免二次 claim。
- 成功写入前必须重新读取最新 Event 并 CAS。若工程师已关闭 Event，诊断结果不得把 Event 从 Closed 改回 Success/Running；返回 `closed_conflict`，保留可观察任务错误，并按明确策略标记未提交产物。
- Agent 当前会在返回前保存报告和诊断 JSON。CR-10 需将结果生成与提交分开：Agent 返回临时/候选产物信息，Task Service 确认事件仍可提交后写结构化结果与报告，再提交 Event Success；如果无法完全原子化，保存 request_id/attempt 关联并提供孤儿产物清理或重试校验。

### 6.1 租约续期

- worker 运行期间定期续租；初始建议续期间隔不大于租约时长的三分之一。实际时长由诊断最长耗时和慢请求测试决定，本文不虚构固定秒数。
- 续租在完整 Repository 锁内检查 Event 为 Running，request_id、claim_token、worker_id 匹配且当前租约未被接管；成功后更新 `diagnosis_lease_until` 并将 revision 加 1，claim_token 不变。
- worker 保存续租返回的新 revision，最终提交必须用最新 revision。
- 续租失败或 fencing 校验失败即失去写入资格。可取消则取消；无法取消的迟到 Agent 结果只能隔离/丢弃，不能更新 Event 或发布为当前诊断结果。

### 6.2 过期回收和任务恢复

- Task Service 在启动时及运行期间扫描 Running Event；服务启动不能无条件把所有 Running 改 Failed，因为同机另一服务进程可能仍在运行。
- 回收方在 Repository 锁内重读，确认 lease 已过期，且 request_id、claim_token、revision 仍与扫描快照一致；随后 CAS 为 Failed，写入 interrupted/lease-expired 错误并更新诊断时间、revision，清空 worker_id/lease_until，保留最后 request_id 和 claim_token。
- 若 worker 先续租，回收因 lease/revision 已变而退出。若回收先成功，旧 worker 的续租和结果提交因状态、revision 或 token 不匹配而失败。
- 回收写入失败不计为恢复成功；Event 保持原 Running，后续扫描可以重试。attempt 只在新 claim 时递增，回收不递增。
- 租约时长与恢复扫描间隔需配置并记录；租约过短会误回收慢请求，过长会延迟崩溃恢复。

## 7. CR-10 Diagnosis Task Service 接口

```text
submit(event_id, request_id) -> TaskResult
retry(event_id, request_id) -> TaskResult
get_status(event_id) -> DiagnosisStatus
start_recovery() -> RecoveryResult
```

`TaskResult` 至少包括 `status`、`event_id`、`request_id`、`claim_token`、`attempts`、`revision`。状态区分 AlreadyRunning、AlreadySuccess、Closed、MaxAttemptsReached、RevisionConflict、LeaseExpired、StaleClaim、RepositoryError。`get_status` 返回持久化状态、attempts、error、updated_at、request_id、claim_token、worker_id、lease_until 和 revision。`start_recovery()` 仅由单一任务服务启动阶段调用，不由页面 rerun 调用。

流程：Dashboard 生成/复用 request_id → Service 原子 claim → 成功后加入 worker pool → worker 续租 → Agent 生成候选结果 → Repository `commit_diagnosis` 同时校验 request_id、claim_token、revision 和 Running 状态 → 仅当前 claim 可提交。相同 request_id 重放只查询原任务，不创建新任务。

## 8. 并发场景处理

### 8.1 两个 Dashboard Session 同时改同一 Event

双方可能都读取 revision `r`。第一方在锁内写成 `r+1`；第二方拿到锁后发现版本已改变，返回 `revision_conflict`。第二方同步内存并提示刷新，不重放旧 Event。

### 8.2 Collector 与 Dashboard 同时操作

Collector 的事件更新、Dashboard 的开始处理/关闭都使用同一 Repository 锁及 revision CAS。若 Collector 已写新 Event，Dashboard 的旧 revision 操作冲突；若 Dashboard 先写 Processing/Closed，Collector 必须基于新状态处理，不得用旧快照覆写。流程不依赖两个进程共享 Manager 内存。

### 8.3 两个诊断任务同时认领

两请求使用各自 request_id，但 claim 在同一 Repository 锁内完成。一个将 Pending/Failed `r` 版本改成 Running `r+1` 并记录 request_id；另一个拿到锁时读到 Running，返回已有任务或 AlreadyRunning。只有赢家可调用 Agent。

### 8.4 诊断完成时 Event 已 Closed

worker 用 claim 时保存的 revision 作为 expected revision 提交 Success。若关闭先成功，CAS 冲突并带回 Closed Event。worker 不覆盖 Closed，不伪报 Success。报告/JSON 若在 Agent 阶段已生成，则按 request_id 归档为未提交产物；不能改事件生命周期状态。

### 8.5 程序异常重启

Running 必须记录 request_id、worker_id 和 lease。服务启动时不能把所有 Running 无条件改 Failed，因为采集器/其他服务进程可能仍在工作。仅当租约到期且对应 claim 仍是当前 revision/request_id 时，在 Repository 锁内 CAS 为 Failed，并保留 request_id 与明确的 interrupted 错误。旧 worker 若迟到提交会因 revision/request_id 不匹配而失败。

租约建议初值需根据 DeepSeek/RAG 请求最长耗时确定；worker 需定期续租。租约过短会误判慢请求，过长会延迟崩溃恢复。需在 CR-10 通过模拟慢 Agent 与 worker 退出测试确定数值。

## 9. CSV 与 SQLite 比较及推荐

| 维度 | CSV + 文件锁 + revision | SQLite + transaction + revision |
|---|---|---|
| 与当前实现兼容 | 高；继续现有 19 列迁移、CSV 分析和人工查看；新增 24 列格式 | 中；需增加 DB Repository 或数据导出层 |
| 并发写入 | 可通过稳定文件锁串行化单机写入；锁协议必须所有 writer 遵守 | 事务和唯一约束由数据库提供，冲突语义更成熟 |
| Windows 支持 | 标准库可做文件锁，但要严格测试锁范围/异常释放 | Windows 支持成熟，事务语义清晰 |
| 读写性能 | 整文件读写，数据小可接受；事件多后成本增长 | 按 Event 查询/更新，适合更高数据量 |
| 运维/迁移成本 | 低，符合 V0.2 原型 | 中，迁移数据、备份、部署和报告查询均需改造 |
| 跨文件事务 | 不解决 CSV+JSON+Markdown 一致性 | 单数据库表可事务化；Markdown 文件仍是外部产物 |
| 多主机部署 | 不推荐共享文件系统锁作为集群协调 | 单机 SQLite 也不等价于高可用多节点；需进一步选服务数据库 |

**明确推荐：CR-09 先实现 CSV + stable sidecar lock + revision CAS。** 项目已明确限定单台 Windows 主机，现有事件流、CR-01 迁移测试和 Dashboard 都直接依赖 CSV；一次引入 SQLite 会扩大 Repository、工具、统计和运维改造面。CSV 方案只在单机受控部署、所有写方遵守同一锁且数据量较小的边界内成立。

若 CR-09 无法可靠实现 Windows 跨进程锁，或需要多节点部署/更高写入并发，则停止继续堆叠文件锁方案，改用 SQLite（单机）或服务型数据库（多节点），而不是假称 CSV 已有事务能力。

## 10. CR-09、CR-10 实施顺序

### CR-09：Repository 并发保护

1. 增加 Event revision 和 request/lease 字段定义；建立 15→新版、19→新版迁移。
2. 实现稳定 sidecar 文件锁及超时错误。
3. 实现 `update_event(..., expected_revision)` 和明确结果类型。
4. 增加原子 claim 接口；迁移 `save_anomaly_event`、`update_anomaly_event` 所有写入口至统一锁。
5. 更新 EventManager/DiagnosisManager 的持久化调用，使它们传 expected revision、处理冲突并仅在成功后同步内存。
6. CR-01 全部旧用例保持，并新增多线程/多进程冲突测试。

### CR-10：Diagnosis Task Service

1. 新增单一任务服务与固定 worker pool；每次服务启动生成 worker_id。
2. 提交/重放按 request_id 幂等；claim 成功后才运行 Agent。
3. 把 DiagnosisManager 的恢复从构造函数副作用拆为服务启动显式恢复；实现 lease 到期 CAS 恢复。
4. 将 Agent/RAG 初始化改为任务首次执行时加载并复用；保持 CR-03 的 OpenAI 延迟客户端。
5. Dashboard 只提交/查询任务，不直接运行 Agent；Collector 接入同一 claim 契约。
6. 保留 CR-04 的 A/B/C/D 故障语义，并增加 Closed 冲突、重复点击和过期 worker 测试。

## 11. 验收测试计划

所有 Repository 测试使用临时 CSV 和独立临时目录；诊断 JSON 使用 patchable 临时路径；报告只用临时目录/假路径。Agent 与 RAG 使用 Stub，不调用真实服务。

| 用例 | 验证点 | 不能证明 |
|---|---|---|
| 新 Event revision | 初始 revision=1；正常写后 +1 | 不证明多进程锁 |
| 19 列旧格式迁移 | 默认 revision/request/worker/lease/token；旧内容保留 | 不证明正式 CSV 当前格式 |
| 24 列新格式 | revision/token/request 字段按 Schema 读取 | 不证明真实生产数据已迁移 |
| 15 列迁移及拒绝格式 | CR-01 历史行为仍保留 | 不证明任意未知 Schema 可恢复 |
| CAS 陈旧写入 | 第二个旧 revision 返回 conflict，CSV 不改变 | 不证明真实磁盘故障耐久性 |
| Event 不存在 | `not_found`，不写入 | 不证明调用方 UI 提示完整 |
| 同进程线程竞争 | 同 revision 两写者只一个成功 | 不证明跨进程锁 |
| 两个子进程竞争 | Windows 文件锁下只一个 claim/update 成功；赢家外记录可读取 | 不证明多主机共享存储语义 |
| 两个 Session 修改 | 旧 Session 冲突后同步最新 Event，不覆盖 | 不证明实际 Streamlit 浏览器交互 |
| Collector 与 Dashboard | 不同 Manager 实例基于相同 CSV 竞争，版本冲突可观察 | 不证明真实传感器硬件时序 |
| 重复诊断 request_id | 同 ID 重放返回原任务，Agent 只调用一次 | Stub 不证明模型服务调用可靠性 |
| 两请求同时 claim | 仅一个 Agent 调用；失败者收到 Running/conflict | 不证明集群任务队列 |
| 状态规则 | Success/Closed 拒绝新请求；Failed retry 新 ID；尝试数上限 3 | 不证明用户权限规则 |
| Close 与诊断完成竞争 | 一个提交先成功；另一个 CAS 冲突且不回退 Closed/Success | 不证明 Markdown/JSON 跨文件事务 |
| 重启与租约恢复 | 过期 claim 变 Failed；未过期不误恢复；迟到旧 worker 被拒绝 | 不证明所有进程暂停时长条件 |
| 续租与 fencing | 续租递增 revision；新 claim 递增 token；旧 request/token 完成提交被拒绝 | 不证明外部 Agent 可强制中止 |
| 写入失败 | `os.replace` 抛异常时原 CSV 保持不变，内存不提前推进 | 不证明系统断电时文件系统具体行为 |
| RAG 延迟初始化 | 导入模块不构造模型；首次任务调用时初始化一次 | Stub 不证明向量质量 |
| 多 Event JSON 并发保存 | 不同 Event 的 JSON 结果都保留 | 不证明 CSV/JSON/报告整体原子性 |

## 12. 风险与待决策事项

### 主要风险

- 新增 CSV 字段会改变 Schema；迁移和锁必须覆盖 CR-01 所保护的所有旧格式行为。
- Windows 文件锁需验证线程内与跨进程语义，不能只做 Mock 锁测试。
- 租约和续期数值未定；未以真实最慢诊断耗时验证前不能可靠判定 Running 是否中断。
- Collector 与 Dashboard 目前是独立进程。若 CR-10 没有统一服务入口，必须依赖 Repository claim 和租约完成协调。
- Agent 当前自己保存 JSON/Markdown；若 CR-10 不调整副作用边界，Event CAS 仍不能避免孤儿报告或 JSON 与 Event 状态不一致。
- JSON Repository 当前整文件读改写且无并发锁，需要和 CR-09/CR-10 一并保护。

### 待决策

1. worker 是否由一个服务进程统一拥有，还是 Dashboard/Collector 两个本机进程都可提交任务？后者依赖完整 claim/lease 协议。
2. 租约和续期间隔按真实最长诊断耗时如何设定？
3. worker_id/lease 是否放 Event CSV，还是独立任务文件？本文暂按 CSV 字段设计。
4. 工程师身份字段来自何种登录/身份源？
5. JSON/Markdown 产物提交失败时，采用保留并标记待清理，还是删除未提交产物？
6. 若 Windows 文件锁测试不过关，是否立即改用 SQLite？

## 13. 文档边界

本文只定义 CR-09/CR-10 的技术契约和实施顺序。没有修改 Python、CSV、JSON、报告或向量库，也没有运行正式业务流程或测试。
