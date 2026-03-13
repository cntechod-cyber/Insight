# 核心流程基线与持久化边界

## 目标

- 固化“核心流程可运行 + 可防回退”的工程基线
- 明确写入边界，避免命令处理器回退为直接 DbContext 写入
- 为后续新增处理器提供统一检查清单

## 核心流程基线

- 主链路：Controller → CommandBus/QueryBus → Pipeline Behaviors → Handler
- 命令链路必须经过事务行为统一提交
- 审计链路采用 Outbox 异步处理，后台任务负责投递与落审计日志
- 启动阶段执行关键配置与依赖检查，Ready 探针输出可诊断失败原因
- 启动安全策略按环境分级：开发环境告警优先，非开发环境可严格阻断

## 持久化边界规则

### 命令处理器（`Insight.Infrastructure/Services/Handlers/*CommandHandler.cs`）

- 禁止直接使用以下写入模式：
  - `_dbContext.<DbSet>.Add/AddAsync`
  - `_dbContext.<DbSet>.Update/Remove`
  - `_dbContext.SaveChanges/SaveChangesAsync`
- 必须显式依赖 `IUnitOfWork`
- `ExecuteUpdateAsync` 仅允许白名单处理器使用

### 后台与基础设施写入组件（`Insight.Infrastructure/Services/**`）

- 直接 `DbContext` 写入仅允许白名单文件：
  - `AuditOutboxProcessor.cs`
  - `DbSystemProtectionStateStore.cs`
  - `EfAuditOutboxWriter.cs`
  - `TransactionManager.cs`
- 除白名单外，其他服务若出现直接写入视为违规

### `ExecuteUpdateAsync` 白名单

- 当前唯一允许文件：`RecoverSystemCommandHandler.cs`

## 自动化守护

- 约束测试文件：`Insight.Tests/Web/CommandHandlerPersistenceConventionTests.cs`
- 已覆盖规则：
  - 命令处理器直接写入禁用
  - 命令处理器必须依赖 `IUnitOfWork`
  - `ExecuteUpdateAsync` 文件级白名单
  - 服务目录直接写入白名单

## 新增命令处理器检查清单

1. 是否注入 `IUnitOfWork`
2. 是否仅通过仓储执行写入
3. 是否避免直接 `DbContext` 写接口
4. 是否具备对应单元测试或集成测试
5. 是否通过持久化约束测试

## 变更流程

若业务确需新增白名单能力，必须同时完成：

1. 更新本文件中的白名单说明
2. 更新 `CommandHandlerPersistenceConventionTests` 规则
3. 通过 `dotnet build` 与 `dotnet test`

## 当前专项补充（2026-03-13）

- 系统保护状态采用“双轨持久化”：
  - `SystemProtectionStates` 保存当前生效模式。
  - `SystemProtectionStateHistories` 保存模式切换历史。
- 硬件保护设置采用数据库覆盖层：
  - `HardwareProtectionSettings` 保存当前动态设置。
  - 运行期行为、看门狗、文件完整性检查器和硬件基线存储都读取该覆盖层。
- 硬件基线管理链路已接通：
  - 查询：`GET /api/v1/licenses/server/baseline`
  - 重建：`POST /api/v1/licenses/server/baseline/rebuild`
- 保护模式历史查询链路已接通：
  - 查询：`GET /api/v1/system/protection-history`
- 运行期文件完整性巡检链路已接通：
  - 查询：`GET /api/v1/system/file-integrity/status`
- 动态设置链路已接通：
  - 查询：`GET /api/v1/system/hardware-protection-settings`
  - 更新：`POST /api/v1/system/hardware-protection-settings`
- 页面入口已与 API 对齐，但仍需遵守原有总线链路：
  - Controller → CommandBus/QueryBus → Pipeline Behaviors → Handler
  - 禁止为页面交互绕开总线直接操作数据库或基线文件

## PR 自检模板

- 推荐使用仓库模板：`.github/PULL_REQUEST_TEMPLATE.md`
- 与核心流程相关的变更，必须勾选“核心流程专项检查”小节
