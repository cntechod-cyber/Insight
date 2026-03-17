# Insight 后续功能实现计划书（结合设计文档与当前实现）

更新时间：2026-03-08  
依据文档：`Insight/design/Insight_MVC架构设计_修订版.md`

## 1. 目标与范围

- 目标：在现有“核心流程已跑通”的基础上，按设计文档优先级推进到“可内测、可扩展、可上线”。
- 本计划覆盖：已实现能力盘点、测试状态、后续迭代任务、每阶段验收标准。
- 计划基线：以设计文档第 27 章 P0/P1/P2/P3 路线图为主线，并结合当前仓库实际代码状态。

## 2. 当前实现状态总览（含测试结论）

> 本次验证命令执行结果：  
> `dotnet build` 成功，`dotnet test` 成功（总计 455，失败 0，成功 455，跳过 0）。

| 模块 | 设计文档对应 | 实现状态 | 是否测试 | 测试结果 |
|---|---|---|---|---|
| 8 层 Pipeline（认证/授权/限流/硬件守卫/验证/审计/幂等/事务） | 第 2 章 | 已实现 | 是 | 相关行为测试通过 |
| 全局异常中间件 + 统一响应体 | 第 0.3 节 | 已实现 | 是 | 中间件与响应模型测试通过 |
| Outbox 写入与后台处理 | 第 2.4、18.2 节 | 已实现（含签名哈希链写入安全日志） | 是 | Processor/Worker/Handler 测试通过 |
| CoreDb 实体映射（License/Hardware/Outbox/Audit/AdminKey/RecoveryToken/Idempotency） | 第 0.2 节 | 已实现（模型层） | 是 | 仓储/处理器/集成流程测试通过 |
| 恢复流程 AdminKey 校验、失败计数、锁控制 | 第 0.4 节 | 已实现 | 是 | `RecoverSystemCommandHandlerTests` 通过 |
| 功能开关、缓存、分布式锁可切换抽象（Memory/Redis 预留） | 第 2.8、4.2、21.2 节 | 已实现抽象 + Memory 实现 | 是 | Switchable 与内存实现测试通过 |
| API 示例（System/License/FeatureFlag）+ Swagger + HealthCheck | 第 3 章、5.6 节 | 已实现基础版本 | 是 | Controller 与 Filter/Options 测试通过 |
| 系统初始化检查 | 第 P1-8 | 已实现（配置/密钥/数据库/关键依赖/完整性） | 是 | `StartupReadinessHealthCheckTests`、`HealthEndpointIntegrationTests` 通过 |
| 健康检查拆分 | 第 P1-4 | 已实现（`/health/live`、`/health/ready`、`/health`） | 是 | 健康端点集成测试通过 |
| 配置管理方案 | 第 P1-9 | 已实现（分层覆盖 + 敏感配置外置） | 是 | `ConfigurationLayeringTests` 通过 |
| IP 全局限流 | 第 P2-11 | 已实现（网关层 + 应用层） | 是 | `RateLimitBehaviorTests`、`HttpClientIpAccessorTests`、`GatewayRateLimitingIntegrationTests` 通过 |
| 迁移策略与正式迁移脚本 | 第 20 章 | 已实现（InitialSchema + 更新/回滚脚本 + 执行说明） | 是 | 本地与 CI 均执行迁移更新和回滚校验 |
| OpenTelemetry 可观测性 | 第 17 章 | 部分实现（Tracing/Metrics 最小闭环 + 配置化开关 + Console 导出） | 是 | `OpenTelemetryOptionsTests` 通过，开发环境可观测到指标输出 |
| API 版本管理 | 第 14 章 | 已实现（路由版本 + Header/Query 协商 + 冲突检测 + 弃用/下线响应头） | 是 | `ApiVersionRouteTests`、`ApiVersioningMiddlewareTests` 覆盖 |
| RabbitMQ 消息队列集成 | 第 18 章 | 部分实现（发布器抽象 + Memory 闭环 + RabbitMQ 连接复用/确认发布/自动声明/重试死信 + 指标与健康检查） | 是 | `AuditOutboxProcessorTests`、`InMemoryAuditOutboxMessageQueueTests`、`RabbitMqAuditOutboxMessagePublisherTests`、`RabbitMqPublisherHealthCheckTests` 通过 |
| 多租户、GraphQL/WebSocket、SDK 生成、性能基准 | 第 23~26 章 | 未实现 | 否 | 无相关代码与测试 |

## 3. 已落地能力与代码锚点

- Pipeline 注册与执行顺序：`Insight.Web/Program.cs`
- 各行为实现：`Insight.Application/Behaviors/*Behavior.cs`
- 全局异常中间件：`Insight.Web/Middleware/GlobalExceptionMiddleware.cs`
- 数据上下文与实体映射：`Insight.Infrastructure/Data/AppDbContext.cs`
- Outbox 处理链：`Insight.Web/Services/AuditOutboxProcessor.cs`、`AuditOutboxWorker.cs`
- 恢复命令处理：`Insight.Web/Services/RecoverSystemCommandHandler.cs`
- 数据库迁移脚本：`scripts/database/update-database.ps1`、`scripts/database/rollback-database.ps1`
- 数据库迁移说明：`docs/operations/database-migrations.md`
- 配置管理说明：`docs/operations/configuration-management.md`
- 健康探针脚本：`scripts/health/smoke-health-probes.ps1`
- 健康探针说明：`docs/operations/health-probes.md`
- 客户端 IP 识别：`Insight.Web/Services/HttpClientIpAccessor.cs`
- 网关限流配置：`Insight.Web/Services/GatewayRateLimitingOptions.cs`
- 限流压测脚本：`scripts/performance/run-rate-limit-load.ps1`
- 限流运行说明：`docs/operations/rate-limiting.md`
- Outbox 队列发布器：`Insight.Web/Services/SwitchableAuditOutboxMessagePublisher.cs`
- Outbox 队列消费者：`Insight.Web/Services/AuditOutboxMessageDispatchWorker.cs`
- Outbox 队列说明：`docs/operations/audit-message-queue.md`
- 核心流程基线：`docs/operations/core-flow-baseline.md`
- CI 门禁：`.github/workflows/ci.yml`（build/test/脱敏扫描/健康探针冒烟/迁移更新/迁移回滚）
- API 版本路由：`Insight.Web/Controllers/*Controller.cs`（`api/v1/*` + 兼容路由）
- API 版本治理中间件：`Insight.Web/Middleware/ApiVersioningMiddleware.cs`
- API 版本测试：`Insight.Tests/Controllers/ApiVersionRouteTests.cs`、`Insight.Tests/Web/ApiVersioningMiddlewareTests.cs`
- OTel 配置与接入：`Insight.Web/Services/Options/OpenTelemetryOptions.cs`、`Insight.Web/Program.cs`
- OTel 配置测试：`Insight.Tests/Web/OpenTelemetryOptionsTests.cs`
- 核心端到端验证：`Insight.Tests/Web/CoreFlowIntegrationTests.cs`

## 4. 测试计划与门禁

- 现状：NUnit 自动化测试已通过，基线为 455/455。
- 迭代门禁：
  - 编译门禁：`dotnet build` 必须通过
  - 回归门禁：`dotnet test` 必须全绿
  - 新特性门禁：每个新增能力必须包含单元测试，跨层流程必须有集成测试
- 覆盖目标：核心链路（Pipeline、Outbox、恢复、授权激活）覆盖率优先保持并提升到设计要求区间。

## 5. 风险与应对

- 风险 1：当前默认 InMemoryDatabase，不适合作为生产持久化
  - 应对：Iteration 1 完成 Migration + 可替换真实数据库配置
- 风险 2：Redis/RabbitMQ 尚未实装，多实例一致性仍有缺口
  - 应对：Iteration 3~4 完成关键基础设施对接
- 风险 3：可观测性与合规能力（OTel、审计增强）未达设计上限
  - 应对：按 P1/P2 路线逐步补齐，先保证可监控再做规模化优化

## 5.1 单实例低吞吐可接受范围说明

- 结论：在单实例、低吞吐、独立运行的场景下，当前实现可接受作为“可运行基线”，但必须完成基础安全与数据库迁移配置。
- 可接受前置条件：
  - 配置强度足够的 `Authentication:ApiKey`，非开发环境开启启动安全严格校验
  - 连接真实数据库并执行迁移脚本，避免 SQLite 文件持久化风险
  - 明确接受 Redis/RabbitMQ 等外部依赖以 Memory Provider 运行的局限
- 约束与影响：
  - 多实例一致性与消息可靠性不足，故不适用于高可用与横向扩展场景
  - 性能基线、GraphQL/WebSocket、SDK 生成与多租户功能可作为“可扩展方向”延后
- 必须完成清单：
  - 设置 `Startup:FailOnPendingMigrations=true`（非开发环境）并确保无待应用迁移
  - 使用外部数据库连接串替换默认 SQLite 文件
  - 启用启动安全校验并配置强度合规的 API Key

## 6. 本周建议立即执行项

1. 完成 Redis 分布式锁真实实现的技术 Spike，评估替换成本  
2. 补齐 RabbitMQ 持久连接健康检查与发布指标监控  
3. 扩展 OTel 导出链路（OTLP/Jaeger）与采样策略  
4. 固化 P1 文档与运维手册，确保 readiness 与启动安全策略一致

## 7. 后续能力分步骤激活计划

### Phase A（P1 基线收口，优先本周）

1. 系统初始化检查（P1-8）
   - 交付：扩展启动检查项为“配置、依赖、密钥、数据库”统一清单
   - 现状：已完成
   - 实施步骤：补齐依赖探针、失败分级、Ready 失败原因标准化输出
   - 验收：关键依赖缺失时 `/health/ready` 返回 503，集成测试覆盖
2. 配置管理方案（P1-9）
   - 交付：分层配置与环境覆盖策略，敏感配置外置
   - 现状：已完成
   - 实施步骤：定义配置优先级、补齐环境模板、增加敏感项缺失校验
   - 验收：开发/测试环境切换验证通过，敏感配置不落库不入仓
3. 健康检查拆分（P1-4）
   - 交付：`/health/live` 与 `/health/ready` 对容器探针可用
   - 现状：已完成
   - 实施步骤：补齐探针脚本与运行说明，纳入 CI 冒烟
   - 验收：探针脚本验证通过，liveness 与 readiness 语义一致
4. API 版本治理（第 14 章）
   - 交付：路由版本、协商策略、冲突检测、弃用提示统一落地
   - 现状：已完成
   - 实施步骤：统一 Header/Query/Route 版本协商优先级，冲突返回标准错误码，输出 `api-selected-version`
   - 验收：版本协商、冲突与弃用头回归测试全部通过

### Phase B（P2 稳定性与扩展）

4. IP 全局限流（P2-11）
   - 交付：网关层 + 应用层双层限流策略
   - 现状：已完成（网关层固定窗口 + 应用层行为限流 + 压测脚本）
   - 实施步骤：先实现应用层真实 IP 识别与配额，再对接网关策略
   - 验收：压测触发阈值、恢复窗口、误伤率指标符合预期
5. RabbitMQ 集成（P2-7 延伸）
   - 交付：Outbox → MQ 投递最小闭环
   - 现状：部分完成（发布抽象 + 内存闭环 + RabbitMQ 连接复用/确认发布/自动声明/重试死信已落地）
   - 实施步骤：抽象消息发布器、实现生产者、补齐重试与死信策略
   - 验收：消息可靠投递、重试可观测、死信可追踪

### Phase C（P3 规模化预研）

6. 读写分离与性能基线（P3-1/P3-9）
   - 交付：读写路由策略 + k6 基线脚本
   - 实施步骤：先完成只读查询路由，再建立 P95/P99 基线与回归对比
   - 验收：关键 API 的 P95/P99 可追踪并形成基线报告
7. GraphQL/WebSocket、多租户、SDK 生成评估（P3-6/7/8）
   - 交付：技术评估文档 + POC 范围界定
   - 实施步骤：明确候选方案、约束条件、实施成本与风险矩阵
   - 验收：输出下一阶段排期输入与技术选型建议

## 8. 最新完成率基线（2026-03-08）

| 级别 | 完成率 | 说明 |
|---|---:|---|
| P0（正确性/安全） | 88% | 核心链路、异常治理、事务边界、输入校验与持久化约束已形成稳定基线 |
| P1（稳定性/性能） | 84% | 健康探针、启动检查、版本治理、配置分级策略与可观测输出已落地 |
| P2（扩展性） | 50% | 限流、迁移、RabbitMQ 基础链路已具备，OTel 最小闭环已落地，RedLock 与缓存分层待实现 |

### P0 证据锚点

- Pipeline 与中间件注册：[Program.cs](Insight.Web/Program.cs)
- 全局异常处理：[GlobalExceptionMiddleware.cs](Insight.Web/Middleware/GlobalExceptionMiddleware.cs)
- 命令处理器持久化约束：[CommandHandlerPersistenceConventionTests.cs](Insight.Tests/Web/CommandHandlerPersistenceConventionTests.cs)
- 输入格式统一校验：[InputFormatValidator.cs](Insight.Application/Validation/InputFormatValidator.cs)

### P1 证据锚点

- 启动就绪检查与结构化失败数据：[StartupReadinessHealthCheck.cs](Insight.Web/Services/HealthChecks/StartupReadinessHealthCheck.cs)
- API 版本协商、冲突检测、弃用头：[ApiVersioningMiddleware.cs](Insight.Web/Middleware/ApiVersioningMiddleware.cs)
- 版本治理测试覆盖：[ApiVersioningMiddlewareTests.cs](Insight.Tests/Web/ApiVersioningMiddlewareTests.cs)
- 启动安全分级校验（开发告警/非开发阻断）：[StartupSecurityConfigurationValidator.cs](Insight.Web/Services/Security/StartupSecurityConfigurationValidator.cs)

### P2 证据锚点

- 迁移脚本与回滚脚本：[update-database.ps1](scripts/database/update-database.ps1)、[rollback-database.ps1](scripts/database/rollback-database.ps1)
- IP 限流链路：[Program.cs](Insight.Web/Program.cs)、[run-rate-limit-load.ps1](scripts/performance/run-rate-limit-load.ps1)
- RabbitMQ 发布链路：[RabbitMqAuditOutboxMessagePublisher.cs](Insight.Infrastructure/Services/Messaging/RabbitMqAuditOutboxMessagePublisher.cs)
- OTel 最小接入：[Program.cs](Insight.Web/Program.cs)、[OpenTelemetryOptions.cs](Insight.Web/Services/Options/OpenTelemetryOptions.cs)
- OTel 配置回归测试：[OpenTelemetryOptionsTests.cs](Insight.Tests/Web/OpenTelemetryOptionsTests.cs)

### 下一阶段优先级建议

1. P2-Redis RedLock：将分布式锁从内存实现切到真实 Redis 方案  
2. P2-OTel 增强：补齐 OTLP/Jaeger 导出、采样策略与告警阈值  
3. P2-缓存分层：设计并落地 L1 + L2 + Bloom，先覆盖高频读路径  

## 9. 下一阶段执行任务拆分（两周滚动）

| 周次 | 任务 | 目标 | 验收标准 | 预估工作量 |
|---|---|---|---|---:|
| Week 1 | OTel 最小闭环接入 | 打通请求链路追踪与关键指标 | 已完成：本地可见指标输出，配置化开关已生效，回归测试通过 | 3~4 人日 |
| Week 1 | Redis RedLock 技术替换 | 让分布式锁具备多实例一致性基础 | 保留现有接口，新增 Redis 实现并可切换；并发冲突场景测试通过 | 3~5 人日 |
| Week 2 | L1+L2+Bloom 缓存分层设计与首批落地 | 降低高频读路径延迟与穿透 | 完成缓存分层抽象；至少 1 条高频查询链路接入；命中率与回源指标可观测 | 4~6 人日 |
| Week 2 | 回归与运维文档收口 | 确保改造可运行可排障 | 更新运行说明、排障手册、配置模板；CI 全绿 | 1~2 人日 |

### 任务依赖

1. RedLock 接入先于缓存分层上线，避免缓存回源写锁不一致  
2. OTel 最小闭环建议先行，为 Week 2 性能与命中率对比提供观测数据  
3. 文档收口在每周末执行，避免实现与说明脱节  

### 每周交付清单

- 代码：功能实现 + 回归测试  
- 配置：可运行的环境变量模板  
- 文档：运行步骤、故障定位、回滚说明  
- 验证：`dotnet build`、`dotnet test`、关键链路手工冒烟
