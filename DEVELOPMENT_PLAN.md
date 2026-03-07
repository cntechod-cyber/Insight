# Insight 后续功能实现计划书（结合设计文档与当前实现）

更新时间：2026-03-07  
依据文档：`Insight/design/Insight_MVC架构设计_修订版.md`

## 1. 目标与范围

- 目标：在现有“核心流程已跑通”的基础上，按设计文档优先级推进到“可内测、可扩展、可上线”。
- 本计划覆盖：已实现能力盘点、测试状态、后续迭代任务、每阶段验收标准。
- 计划基线：以设计文档第 27 章 P0/P1/P2/P3 路线图为主线，并结合当前仓库实际代码状态。

## 2. 当前实现状态总览（含测试结论）

> 本次验证命令执行结果：  
> `dotnet build` 成功，`dotnet test` 成功（总计 354，失败 0，成功 354，跳过 0）。

| 模块 | 设计文档对应 | 实现状态 | 是否测试 | 测试结果 |
|---|---|---|---|---|
| 8 层 Pipeline（认证/授权/限流/硬件守卫/验证/审计/幂等/事务） | 第 2 章 | 已实现 | 是 | 相关行为测试通过 |
| 全局异常中间件 + 统一响应体 | 第 0.3 节 | 已实现 | 是 | 中间件与响应模型测试通过 |
| Outbox 写入与后台处理 | 第 2.4、18.2 节 | 已实现（含签名哈希链写入安全日志） | 是 | Processor/Worker/Handler 测试通过 |
| CoreDb 实体映射（License/Hardware/Outbox/Audit/AdminKey/RecoveryToken/Idempotency） | 第 0.2 节 | 已实现（模型层） | 是 | 仓储/处理器/集成流程测试通过 |
| 恢复流程 AdminKey 校验、失败计数、锁控制 | 第 0.4 节 | 已实现 | 是 | `RecoverSystemCommandHandlerTests` 通过 |
| 功能开关、缓存、分布式锁可切换抽象（Memory/Redis 预留） | 第 2.8、4.2、21.2 节 | 已实现抽象 + Memory 实现 | 是 | Switchable 与内存实现测试通过 |
| API 示例（System/License/FeatureFlag）+ Swagger + HealthCheck | 第 3 章、5.6 节 | 已实现基础版本 | 是 | Controller 与 Filter/Options 测试通过 |
| 迁移策略与正式迁移脚本 | 第 20 章 | 部分实现（有 DbContext，无 Migration 文件） | 否 | 尚未形成迁移链路验证 |
| OpenTelemetry 可观测性 | 第 17 章 | 未实现 | 否 | 无相关代码与测试 |
| API 版本管理 | 第 14 章 | 未实现 | 否 | 无相关代码与测试 |
| RabbitMQ 消息队列集成 | 第 18 章 | 未实现（当前为进程内事件） | 否 | 无相关代码与测试 |
| 多租户、GraphQL/WebSocket、SDK 生成、性能基准 | 第 23~26 章 | 未实现 | 否 | 无相关代码与测试 |

## 3. 已落地能力与代码锚点

- Pipeline 注册与执行顺序：`Insight.Web/Program.cs`
- 各行为实现：`Insight.Application/Behaviors/*Behavior.cs`
- 全局异常中间件：`Insight.Web/Middleware/GlobalExceptionMiddleware.cs`
- 数据上下文与实体映射：`Insight.Infrastructure/Data/AppDbContext.cs`
- Outbox 处理链：`Insight.Web/Services/AuditOutboxProcessor.cs`、`AuditOutboxWorker.cs`
- 恢复命令处理：`Insight.Web/Services/RecoverSystemCommandHandler.cs`
- 核心端到端验证：`Insight.Tests/Web/CoreFlowIntegrationTests.cs`

## 4. 后续功能实现计划（4 周，按优先级）

## Iteration 1（Week 1，P0 收口：正确性与安全）

1. 数据库迁移落地（高优先）
   - 交付：`InitialSchema` 迁移 + 回滚脚本 + 环境执行说明
   - 验收：`dotnet ef database update` 可完成建表；CI 可重复执行
2. 事务边界与写路径收口
   - 交付：所有写命令统一经 `TransactionBehavior` + UoW 约束
   - 验收：异常回滚用例覆盖关键写流程
3. 安全基线补强（P0-6/P0-8）
   - 交付：敏感字段脱敏策略、日志脱敏统一入口
   - 验收：脱敏测试 + 负向扫描不出现明文敏感信息
4. 文件完整性基线（P0-7）
   - 交付：启动时完整性检查最小版本（基线文件 + 校验器）
   - 验收：篡改检测测试通过，异常时可阻断启动或降级告警

## Iteration 2（Week 2，P1：稳定性与工程化）

1. API 版本管理（P1-7）
   - 交付：`/api/v1/*` 路由与版本弃用策略
   - 验收：版本路由测试、兼容性回归通过
2. 系统初始化检查（P1-8）
   - 交付：启动阶段检查器（配置、依赖、密钥、数据库）
   - 验收：关键依赖缺失时阻止服务进入 Ready
3. 配置管理方案（P1-9）
   - 交付：分层配置与环境覆盖策略，敏感配置外置
   - 验收：开发/测试环境切换验证通过
4. 健康检查拆分（P1-4）
   - 交付：`/health/live` 与 `/health/ready`
   - 验收：容器探针脚本验证通过

## Iteration 3（Week 3，P2：可扩展能力）

1. OpenTelemetry 分布式追踪（P2-6）
   - 交付：Trace/Span 基础埋点与请求链路关联
   - 验收：核心写操作可完整追踪
2. 迁移策略完善（P2-9）
   - 交付：灰度迁移、回滚演练脚本、锁冲突监控
   - 验收：演练报告通过
3. Redis 实装（缓存 + 分布式锁）（P2-8/P2-10）
   - 交付：`IRedis*` 真实实现，切换策略从“回退”升级为“可生产”
   - 验收：多实例联调下幂等与限流行为正确
4. IP 全局限流（P2-11）
   - 交付：网关层 + 应用层双层限流策略
   - 验收：压测触发阈值行为与恢复行为符合预期

## Iteration 4（Week 4，P3：规模化能力预研）

1. RabbitMQ 集成（P2-7 延伸）
   - 交付：Outbox → MQ 投递链路最小闭环
   - 验收：消息可靠投递、重试、死信可观测
2. 读写分离与性能基线（P3-1/P3-9）
   - 交付：读写路由策略 + k6 基线脚本
   - 验收：关键 API 的 P95/P99 基线可追踪
3. GraphQL/WebSocket、多租户、SDK 生成评估（P3-6/7/8）
   - 交付：技术评估文档 + POC 范围界定
   - 验收：形成下一阶段排期输入

## 5. 测试计划与门禁

- 现状：NUnit 自动化测试已通过，基线为 354/354。
- 迭代门禁：
  - 编译门禁：`dotnet build` 必须通过
  - 回归门禁：`dotnet test` 必须全绿
  - 新特性门禁：每个新增能力必须包含单元测试，跨层流程必须有集成测试
- 覆盖目标：核心链路（Pipeline、Outbox、恢复、授权激活）覆盖率优先保持并提升到设计要求区间。

## 6. 风险与应对

- 风险 1：当前默认 InMemoryDatabase，不适合作为生产持久化
  - 应对：Iteration 1 完成 Migration + 可替换真实数据库配置
- 风险 2：Redis/RabbitMQ 尚未实装，多实例一致性仍有缺口
  - 应对：Iteration 3~4 完成关键基础设施对接
- 风险 3：可观测性与合规能力（OTel、审计增强）未达设计上限
  - 应对：按 P1/P2 路线逐步补齐，先保证可监控再做规模化优化

## 7. 本周建议立即执行项

1. 先落地数据库 Migration，形成可复现建库链路  
2. 实现 API 版本管理与启动检查器，建立工程化基线  
3. 引入 OpenTelemetry 最小可用埋点，打通排障链路  
4. 完成 Redis 分布式锁真实实现的技术 Spike，评估替换成本
