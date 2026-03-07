# Insight 开发计划（3 周交付路线）

更新时间：2026-02-28
作者：开发团队

## 目标
- 在 3 周内将项目从“框架完备、业务缺失”推进到“可部署内测”状态。
- 输出可执行的基础组件：MediatR 管道行为、EF Core `AppDbContext` 与初始迁移、Outbox 审计、默认内存缓存支持（预留 Redis 扩展点）、事务与幂等、全局异常处理、示例 API。

## 高层里程碑（3 周）
- Sprint0（准备，1 天）
  - 锁定依赖版本、更新 `SharedPackages`、CI skeleton、环境变量清单。
- Week1（核心骨架与持久化）
  - MediatR 注册与 8 层 Pipeline 行为框架
  - 全局异常中间件与统一响应格式
  - `AppDbContext` 基础模型与初始迁移 skeleton
  - Outbox 写入接口与 AuditBehavior
- Week2（缓存与安全）
  - 默认内存实现的 `IFailureCounter`/`IDistributedLock`/`IFeatureFlag`（预留 Redis 适配）
  - RateLimitBehavior、IdempotencyBehavior（内存实现）
  - TransactionBehavior 与 UnitOfWork 完整化
  - `IAdminKeyService` 与恢复令牌原子消费逻辑
- Week3（审计 Worker、事件订阅、API 与可观测性）
  - Outbox Worker（签名/哈希/写入 SecurityAuditLogs）
  - 典型事件订阅者（告警、缓存失效、健康更新）
  - 示例控制器：System, License, FeatureFlag；Swagger；ApiResponse
  - OpenTelemetry、HealthChecks、Serilog 集成
  - 文档、迁移说明、CI 完成

## 详细任务清单（优先级与估时）
说明：估时为人-小时（可由 2 人并行完成），验收标准在每项列出。

### Sprint0（4h）
- Task S0.1：确定并固定依赖版本（MediatR、EF Core、Serilog、OTel） — 2h
  - 验收：`dotnet build` / `dotnet test` 成功，`Insight.SharedPackages` 更新
- Task S0.2：补充 `appsettings.Development.json.example` 与 CI skeleton — 2h
  - 验收：CI pipeline skeleton 存在，README 更新

### Week1 核心（约 30h）
- Task W1.1：集成 MediatR 并在 `Program.cs` 注册行为顺序（Authentication → Authorization → RateLimit → HardwareGuard → DataValidation → Audit → Idempotency → Transaction） — 8h
  - 验收：能发送简单命令并看到行为链被调用（单元测试）
- Task W1.2：实现并注册 `GlobalExceptionMiddleware` 与统一 `ApiResponse` 格式 — 4h
  - 验收：Controller 抛异常返回统一失败结构，traceId 可用（集成测试）
- Task W1.3：创建 `AppDbContext`（包含设计文档中关键表）并生成初始迁移 skeleton — 12h
  - 验收：`dotnet ef migrations add InitialSchema` 成功，迁移脚本包含 `HardwareProfiles`、`Licenses`、`SecurityAuditLogs`、`AuditLogOutbox`、`AdminKeys`、`RecoveryTokens`、`IdempotencyRecords`
- Task W1.4：实现 `IOutboxWriter`，并在 `AuditBehavior` 中写入 Outbox 表（独立事务） — 4h
  - 验收：发起命令后 `AuditLogOutbox` 有记录（集成测试）
- Task W1.5：基础 DI 注册（Behaviors、Outbox、EventPublisher） — 2h
  - 验收：`dotnet build`/`dotnet test` 通过

### Week2 缓存与安全（约 30h）
- Task W2.1：实现默认内存工具（`IFailureCounter`、`IDistributedLock`、`IFeatureFlag`）并保留 Redis 接口契约 — 8h
  - 验收：内存实现测试通过，Redis 可在后续无侵入替换
- Task W2.2：实现 `RateLimitBehavior`（内存原子计数） — 5h
  - 验收：高并发下限流触发（集成测试）
- Task W2.3：实现 `IdempotencyBehavior`（内存锁 + 缓存） — 5h
  - 验收：同一 RequestId 重复请求返回缓存结果，不重复执行业务
- Task W2.4：完善 UnitOfWork 的事务操作，提供 `BeginTransactionAsync` / `CommitAsync` / `RollbackAsync` — 6h
  - 验收：命令内部异常导致 DB 回滚（集成测试）
- Task W2.5：`IAdminKeyService` 与恢复令牌原子消费、失败计数器逻辑 — 6h
  - 验收：`RecoverSystemCommand` HappyPath 与超限失败路径测试通过

### Week3 审计与 API（约 38h）
- Task W3.1：Outbox Worker：读取 Outbox、计算哈希/签名、写入 `SecurityAuditLogs`（重试与幂等） — 8h
  - 验收：Worker 将 Outbox 条目可靠写入 `SecurityAuditLogs`，签名与链哈希正确
- Task W3.2：实现事件订阅者（发送告警、清缓存、更新健康） — 6h
  - 验收：发布事件后订阅者按预期执行（单元测试）
- Task W3.3：示例控制器与路由（`SystemController`、`LicenseController`、`FeatureFlagController`），并集成 Swagger — 10h
  - 验收：示例 API 完成端到端路径（认证→授权→限流→审计→处理→Outbox）
- Task W3.4：Observability（OpenTelemetry traces、metrics、HealthChecks、Serilog） — 6h
  - 验收：Tracing 可收集、`/health` 返回 OK
- Task W3.5：文档、迁移说明、CI 完整化、部署脚本 — 8h
  - 验收：CI 绿灯、迁移脚本可执行、README 完整

## 资源与角色建议
- 推荐团队规模：2-3 人并行（后端 2、QA 1）；若人更多可更快完成
- 必需技能：.NET 10 / C# 12、EF Core、MediatR、OpenTelemetry、NUnit/Moq、数据库（SQL Server / PostgreSQL）

## 验收准则（总体）
1. 编译通过：`dotnet build` 无错误；警告数 <= 1（目标 0）
2. 测试：现有 187 个测试全部通过；新增关键行为单元/集成测试通过
3. 迁移：`dotnet ef database update` 能创建 schema
4. 行为链：示例写操作能完整走过行为链并最终在审计表中留痕
5. 安全：恢复流程的 AdminKey 验证、失败计数、防暴力逻辑通过测试
6. 可观测：Tracing/HealthChecks/Logging 可用

## 风险与缓解
- 当前默认使用内存缓存：单实例可满足开发与联调，多实例部署前需切换 Redis 实现并完成回归
- 预览版 .NET：当前使用 .NET 10 预览，CI 需锁定 SDK 版本或在 README 强调 SDK 要求
- 加密签名性能：审计签名为 CPU 密集操作，应放入后台 Worker 执行

## 立即启动的第一批任务（优先且最小可验证）
1. 在 `Insight.Application` 集成 MediatR 并创建空 Behavior 类（Authentication, Authorization, RateLimit, HardwareGuard, DataValidation, Audit, Idempotency, Transaction）
2. 在 `Insight.Web` 实现 `GlobalExceptionMiddleware` 并注册
3. 在 `Insight.Infrastructure` 创建 `AppDbContext` skeleton 并生成初始迁移（`AuditLogOutbox`、`SecurityAuditLogs`、`Licenses`、`HardwareProfiles` 等表）

运行验证命令：
```powershell
cd c:\Users\chenk\source\repos\Insight
dotnet build
dotnet test
dotnet ef migrations add InitialSchema --project Insight.Infrastructure --startup-project Insight.Web
```

## 交付物清单
- `DEVELOPMENT_PLAN.md`（本文件）
- `AppDbContext` 与迁移脚本
- Pipeline 行为实现（各类 Behavior）
- `GlobalExceptionMiddleware` 与统一 `ApiResponse`
- `IOutboxWriter` 与 Outbox Worker
- 缓存工具类（FailureCounter、DistributedLock、FeatureFlag）默认内存实现与 Redis 适配契约
- 示例 API 与 Swagger
- CI 配置与运行脚本

---

如果您批准，我将把当前 TODO 标记推进并立刻在仓库中创建 MediatR 行为骨架、`GlobalExceptionMiddleware` 与 `AppDbContext` skeleton（将修改/新增若干文件），然后运行 `dotnet build` 与 `dotnet test` 进行验证，并把结果回报给您。
