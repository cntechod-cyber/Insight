# 基于最小实现原则的总线开发指南

更新时间：2026-03-13

## 1. 文档目标

本指南用于说明当前项目中的命令总线、查询总线与管道行为是如何实现的，以及在新模块开发时，如何遵循“最小实现原则”逐步引入这些能力，而不是一开始就把认证、授权、限流、审计、幂等、硬件保护全部压上去。

适用范围：

- 新功能模块初期设计
- 控制器到应用层的调用约束
- 管道行为的渐进式启用策略
- 后续将横切能力从“可选”演进为“强制”的实施路径

## 2. 当前项目中的总线是如何实现的

### 2.1 总体结构

当前项目中的总线不是外部消息总线，也不是分布式事件总线，而是进程内的请求分发机制。

主链路如下：

1. Controller 接收 HTTP 请求
2. Controller 调用 `ICommandBus` 或 `IQueryBus`
3. 总线解析对应 Handler
4. 如果已注册 `IPipelineDispatcher`，则先执行管道行为链
5. 最终进入具体 Handler 完成业务处理

对应代码锚点：

- 应用层注册入口：`Insight.Application/Extensions/ServiceCollectionExtensions.cs`
- 命令总线：`Insight.Application/Services/CommandBus.cs`
- 查询总线：`Insight.Application/Services/QueryBus.cs`
- 管道调度器：`Insight.Application/Services/PipelineDispatcher.cs`
- Web 侧行为注册：`Insight.Web/Program.cs`

### 2.2 Handler 注册方式

`AddApplicationServices` 会扫描程序集中的以下泛型接口实现，并自动注册到依赖注入：

- `ICommandHandler<TCommand, TResult>`
- `ICommandHandlerVoid<TCommand>`
- `IQueryHandler<TQuery, TResult>`
- `IEventHandler<TEvent>`
- `IValidator<T>`

这意味着当前项目的“总线约束”本质上是：

- 请求类型与处理器通过泛型接口绑定
- 控制器不直接依赖具体实现类
- 横切能力通过 `IPipelineBehavior<TRequest, TResponse>` 插入

### 2.3 当前已注册的管道行为顺序

当前在 `Insight.Web/Program.cs` 中，行为注册顺序如下：

1. `AuthenticationBehavior`
2. `AuthorizationBehavior`
3. `LicenseEntitlementBehavior`
4. `RateLimitBehavior`
5. `HardwareGuardBehavior`
6. `DataValidationBehavior`
7. `AuditBehavior`
8. `IdempotencyBehavior`
9. `TransactionBehavior`

`PipelineDispatcher` 在执行时会对解析出的行为序列做一次反转，因此“先注册的行为是最外层行为”。

也就是说，当前语义近似为：

`认证 -> 授权 -> 许可证治理 -> 限流 -> 硬件保护 -> 数据校验 -> 审计 -> 幂等 -> 事务 -> Handler`

## 3. 什么是最小实现原则

最小实现原则不是“不做架构”，而是：

1. 先只实现能支撑业务闭环的最少链路
2. 不在初期提前实现尚未产生价值的横切能力
3. 保留后续接入总线和管道行为的结构位置
4. 避免初期因为治理项过多而拖慢业务验证

在当前项目里，最小实现原则建议解释为：

- 可以保留 `CommandBus` / `QueryBus`，但暂时不注册或少注册管道行为
- 可以直接实现 Handler，不必一开始就实现所有请求接口标记
- 可以先只让业务跑通，再逐步补认证、授权、审计、幂等等横切能力

## 4. 初期是否可以一个行为都不实现

可以。

从当前代码结构看，`CommandBus` 和 `QueryBus` 在没有 `IPipelineDispatcher` 或没有注册行为时，仍然可以直接调用 Handler。

因此，新模块初期存在三种可接受方案。

### 方案 A：完全不走总线

Controller 直接调用应用服务或处理器。

优点：

- 实现最快
- 适合一次性原型验证

缺点：

- 后续补统一事务、审计、幂等时改造范围大
- Controller 更容易直接耦合基础设施和数据库

适用场景：

- 短期原型
- 极小功能验证
- 明确会被替换的试验代码

### 方案 B：保留总线，但不挂任何行为

这是当前项目最推荐的“最小实现”起点。

优点：

- 调用入口统一
- 后续补行为时不需要推翻控制器层调用方式
- Handler 的组织方式与现有项目保持一致

缺点：

- 仍需要定义请求与 Handler 类型
- 比“直接调服务”多一层抽象

适用场景：

- 预期后续会逐步补治理能力的正式模块
- 希望早期轻量，但不想后期大改架构

### 方案 C：保留总线，只启用最少行为

推荐的最少行为组合为：

1. `DataValidationBehavior`
2. `TransactionBehavior`

原因：

- 参数校验通常很快就会成为刚需
- 数据写入型命令在演进中通常需要事务边界

适用场景：

- 已经进入“从原型向可维护代码演进”的阶段
- 业务写操作较多

## 5. 渐进式接入建议

### Phase 0：纯业务闭环阶段

目标：先证明业务本身成立。

建议实现：

- Controller
- Request Model
- Command / Query
- Handler
- 基础仓储或应用服务

建议暂不实现：

- 认证
- 授权
- 许可证治理
- 限流
- 审计
- 幂等
- 硬件保护

最低标准：

- 能完成一条完整业务主链路
- 有最基本的失败处理
- 不绕过应用层直接在 Controller 中写复杂业务逻辑

### Phase 1：稳定输入与数据一致性阶段

目标：保证数据和输入不失控。

建议新增：

- `IValidator<T>`
- `DataValidationBehavior`
- `TransactionBehavior`

此阶段开始，建议所有写操作都进入命令处理器，而不是继续散落在 Controller 或 Page Model 中。

### Phase 2：用户身份与权限边界阶段

目标：将“谁可以做什么”从业务代码中抽离出来。

建议新增：

- `IAuthenticatedRequest`
- `IAuthorizedRequest` 或 `IRequiredPermissionRequest`
- `AuthenticationBehavior`
- `AuthorizationBehavior`

此阶段后，Handler 中不应再写大量手工角色判断。

### Phase 3：运行治理阶段

目标：把可重复、可审计、可控的系统性治理能力加上去。

建议新增：

- `AuditBehavior`
- `IdempotencyBehavior`
- `RateLimitBehavior`

典型适用对象：

- 对外 API
- 重试概率高的命令
- 运维敏感操作
- 金融、审批、发证等重复提交成本高的场景

### Phase 4：平台保护阶段

目标：在系统进入生产治理期后，再引入重型保护机制。

建议新增：

- `LicenseEntitlementBehavior`
- `HardwareGuardBehavior`

这两类行为都不适合在模块最初期一上来就全量接入，因为它们会显著抬高调试和联调成本。

## 6. 对当前项目的具体优化建议

基于当前项目现状，建议未来新模块采用“可裁剪注册”策略，而不是继续默认把全部行为一次性挂上。

### 6.1 建议保留总线骨架

即使采用最小实现原则，也建议继续保留：

- `ICommandBus`
- `IQueryBus`
- Handler 扫描注册

原因：

- 当前项目已经以此为中心组织应用层
- 后续补行为不需要改变控制器调用模式
- 便于统一测试和约束代码结构

### 6.2 建议让行为注册配置化

当前 `Insight.Web/Program.cs` 是直接硬编码注册所有行为。后续更合理的方式应是：

1. 提供一组管道开关配置
2. 允许开发环境、早期模块、受控测试环境只启用部分行为
3. 在生产环境启用完整行为链

建议的配置分组：

- `Pipeline:EnableValidation`
- `Pipeline:EnableTransaction`
- `Pipeline:EnableAuthentication`
- `Pipeline:EnableAuthorization`
- `Pipeline:EnableAudit`
- `Pipeline:EnableIdempotency`
- `Pipeline:EnableRateLimit`
- `Pipeline:EnableLicenseEntitlement`
- `Pipeline:EnableHardwareGuard`

### 6.3 建议区分“开发初期默认行为组”与“生产默认行为组”

开发初期默认行为组建议：

- Validation
- Transaction

生产默认行为组建议：

- Authentication
- Authorization
- LicenseEntitlement
- RateLimit
- HardwareGuard
- Validation
- Audit
- Idempotency
- Transaction

## 7. 新模块开发落地规则

### 7.1 初期必须遵守的规则

1. Controller 不直接写核心业务流程。
2. 即使先不接完整管道，也建议通过 Command / Query 进入 Handler。
3. 不允许为“先跑通”而直接在 Controller 中读写多个表并堆砌条件分支。
4. 不允许在 Page 或 Controller 里直接复制权限、限流、审计逻辑。

### 7.2 初期可以暂缓的能力

以下能力在没有真实业务压力前可以暂不实现：

- 幂等
- 审计出箱
- 许可证授权能力拦截
- 硬件保护
- 全局限流
- 复杂角色权限模型

### 7.3 一旦进入正式业务阶段就应补齐的能力

以下能力一旦该模块开始承接正式用户或正式数据，就不应继续缺失：

- 输入校验
- 事务边界
- 认证
- 授权
- 基本审计

## 8. 推荐的最小实现模板

对于一个新业务功能，推荐的最小起步模板如下：

1. 定义 Request Model
2. 定义 Command 或 Query
3. 定义 Handler
4. 定义 Validator（至少对输入做基本校验）
5. Controller 调用 `CommandBus` / `QueryBus`
6. 初期只启用 Validation + Transaction

即：

`Controller -> CommandBus / QueryBus -> Validation -> Transaction -> Handler`

这已经足够支撑大多数新模块的初期实现。

## 9. 不建议的做法

以下做法在当前项目中不建议继续扩大：

1. 为了省事，绕开总线直接在 Controller 中操作数据库。
2. 一开始就把所有行为都强制接到新模块上，导致联调成本过高。
3. 完全不预留总线入口，等后期再整体回炉重构。
4. 把认证、授权、审计、幂等等逻辑散落在多个 Handler 内部手写。

## 10. 最终建议

对当前项目而言，最合理的方向不是“去掉总线”，而是“保留总线、裁剪流程”。

结论如下：

1. 总线骨架建议保留，因为它已经是当前应用层组织方式的中心。
2. 管道行为不应在所有阶段一次性全开，应从最小实现原则出发逐步接入。
3. 新模块的推荐起步策略是：只保留 Command / Query + Handler，并只启用 Validation 与 Transaction。
4. 当模块进入正式运行期，再逐步补 Authentication、Authorization、Audit、Idempotency、RateLimit。
5. LicenseEntitlement 与 HardwareGuard 属于平台治理能力，应在模块稳定后再接入，而不是在初始开发阶段强制上齐。

如果后续要继续优化当前项目，下一步建议是把 `Insight.Web/Program.cs` 中的行为注册改造成“按配置启用”的注册方式，让最小实现原则可以从文档约束落地为可执行的启动配置。