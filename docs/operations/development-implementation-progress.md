# 开发实现进度文档（用户/角色/权限模块）

更新时间：2026-03-10（已纳入 Iteration A 完成 + Iteration B 持续推进）  
适用范围：`Insight.Web`、`Insight.Application`、`Insight.Infrastructure` 中用户、角色、权限相关能力

## 1. 总览结论

- 当前三大模块状态：可用但未全面完善。
- 核心 RBAC 主链路（用户-角色-权限）已实现并可运行。
- 企业级账号安全、登录认证体系、组织部门能力、批量导入导出能力存在明显缺口。
- 按目标能力清单评估，整体覆盖约 60%~70%。

## 1.1 未完成能力清单（截至 2026-03-10）

- 登录安全：异常登录检测高级策略已补齐基础版（设备指纹 + 地理网段联合判定）。
- 权限模型：按钮/数据权限分配链路待补齐，权限树层级待扩展菜单/按钮联动。
- 权限分配：前端资源配置与全选/反选联动未完成。
- 角色复制：前端联动与审计记录完善待补齐。
- 会话刷新：权限变更后主动下线通知链路待补齐。
- 日志与审计：登录日志检索与 CSV/Excel 导出已补齐。
- 批量与导入导出：Excel 导入/导出与批量启停待补齐。
- 数据迁移：`PermissionResource` 与 `RolePermissionBindings` 迁移脚本待补齐。
- 约束完善：资源绑定唯一约束与层级约束待补齐。

## 2. 模块进度概览

| 模块 | 当前状态 | 覆盖判断 |
|---|---|---|
| 用户模块 | 已具备新增、查询、编辑、禁用、删除、列表能力 | 中等 |
| 角色模块 | 已具备新增、编辑、禁用、删除、列表、角色反查用户能力 | 中高 |
| 权限模块 | 已具备权限目录、权限树、授予/撤销、角色权限、用户最终权限查询 | 中高 |

## 3. 能力清单覆盖（按业务目标）

| 能力域 | 覆盖状态 | 说明 |
|---|---|---|
| 1. 用户信息管理 | 已实现 | 已具备用户 CRUD、状态禁用、锁定、头像、手机号与扩展资料字段 |
| 2. 账号安全 | 已实现 | 已具备密码设置/修改/重置、强度校验、验证码、失败锁定 |
| 3. 登录与认证 | 已实现（核心） | 已具备用户名密码登录/退出/强制下线，HMAC SSO 已补齐 |
| 4. 角色与权限控制 | 已实现（核心） | 角色管理 + 角色权限绑定 + RBAC 校验已落地 |
| 5. 组织/部门管理 | 已实现（基础） | 已补齐部门管理与用户部门筛选能力 |
| 6. 日志与审计 | 部分实现 | 已有审计链路与角色/权限/登录审计查询接口及 CSV/Excel 导出 |
| 7. 批量与导入导出 | 部分实现 | 已补齐用户导入与 CSV 导出；Excel 导入/导出与批量启停待补齐 |
| 8. 接口与扩展 | 部分实现 | 已有用户查询与权限校验相关接口；认证接口体系不完整 |

## 4. 已落地能力锚点

### 4.1 用户管理

- 控制器：`Insight.Web/Controllers/UserController.cs`
- 命令：`CreateUserCommand`、`UpdateUserCommand`、`DisableUserCommand`、`DeleteUserCommand`
- 查询：`GetUserByUserIdQuery`、`GetUserListQuery`
- 处理器：`Insight.Infrastructure/Services/Handlers/*User*Handler.cs`

### 4.2 角色管理

- 控制器：`Insight.Web/Controllers/RoleController.cs`
- 命令：`CreateRoleCommand`、`UpdateRoleCommand`、`DisableRoleCommand`、`DeleteRoleCommand`、
  `CopyRoleCommand`
- 查询：`GetRoleListQuery`、`GetRoleUsersQuery`
- 处理器：`Insight.Infrastructure/Services/Handlers/*Role*Handler.cs`

### 4.3 权限管理

- 控制器：`Insight.Web/Controllers/PermissionController.cs`
- 命令：`GrantRolePermissionCommand`、`RevokeRolePermissionCommand`
- 命令：`BatchGrantRolePermissionsCommand`、`RefreshUserPermissionsCommand`
- 查询：`GetPermissionCatalogQuery`、`GetPermissionTreeQuery`
- 查询：`GetRolePermissionsQuery`、`GetUserEffectivePermissionsQuery`
- 处理器：`GrantRolePermissionCommandHandler`、`RevokeRolePermissionCommandHandler`
- 处理器：`BatchGrantRolePermissionsCommandHandler`、`RefreshUserPermissionsCommandHandler`
- 处理器：`GetPermissionCatalogQueryHandler`、`GetPermissionTreeQueryHandler`
- 处理器：`GetRolePermissionsQueryHandler`、`GetUserEffectivePermissionsQueryHandler`

### 4.4 RBAC 校验链

- 授权行为：`Insight.Application/Behaviors/AuthorizationBehavior.cs`
- 权限校验：`Insight.Infrastructure/Services/Security/RolePermissionChecker.cs`
- 模块权限注册：`ModulePermissionRegistry` + `*PermissionProvider`

## 5. 关键缺口清单

### P0（高优先级）

1. 账号密码体系：已补齐密码存储、修改、重置、强度校验。
2. 登录会话体系：已补齐用户名密码登录、退出登录、强制下线。
3. 登录安全策略：已补齐失败次数锁定、验证码挑战与异常登录检测（客户端 IP、设备指纹与地理网段联合判定）。

### P1（中优先级）

1. 细粒度权限模型缺失：菜单权限、按钮权限、数据权限。
2. 审计检索能力不足：统一审计聚合视图与检索性能优化能力。
3. 用户资料字段不足：手机号、头像、扩展资料字段已补齐。

### P2（可排期）

1. 组织/部门模型与数据隔离策略。
2. 批量导入导出能力（Excel 导入、批量导出、批量启停）。
3. 企业 SSO 集成能力。

## 6. 建议迭代路线

### 6.1 重新排期（2026-03-10）

- Iteration 1：账号密码体系、登录会话、登录安全策略
- Iteration 2：菜单/按钮/数据权限模型、审计日志查询接口、权限配置扩展校验
- Iteration 3：组织部门能力与数据隔离、批量导入导出、企业 SSO
- 短周期补齐项：角色启用接口（已完成）、用户角色解绑接口（已完成）、主动下线通知机制

### Iteration 1（建议 1~2 周）

- 完成账号密码与登录会话闭环。
- 增加用户锁定状态与登录失败锁定策略。
- 补充对应单元测试与集成测试。

### Iteration 2（建议 1~2 周）

- 落地菜单/按钮/数据权限模型。
- 完成权限配置 API 与 RBAC 扩展校验。
- 提供审计日志查询接口。

### Iteration 3（建议 1~2 周）

- 落地组织部门能力与数据隔离。
- 增加批量导入导出能力。
- 输出运维操作文档与接口使用文档。

## 7. 验收建议

- 构建门禁：`dotnet build` 全绿。
- 测试门禁：`dotnet test` 全绿。
- 业务门禁：用户、角色、权限全链路测试覆盖核心路径与异常路径。
- 安全门禁：认证、授权、锁定、审计全链路可验证。

## 8. 角色权限专项检查（2026-03-09）

### 8.1 角色管理功能

| 功能项 | 状态 | 进度说明 |
|---|---|---|
| 角色列表-查看所有角色 | 已实现 | 已提供角色列表接口 |
| 角色列表-按名称筛选 | 已实现 | `GET /api/v1/roles` 支持 `name` 参数 |
| 角色列表-按状态筛选 | 已实现 | 支持 `status` 参数并校验枚举合法性 |
| 角色列表-按创建时间筛选 | 已实现 | 支持 `createdFrom`、`createdTo` 参数 |
| 角色列表-分页 | 已实现 | 支持 `page`、`pageSize` 参数并返回分页结果 |
| 角色列表-搜索 | 已实现 | 支持 `keyword` 对名称/描述检索 |
| 角色新增/编辑名称与描述 | 已实现 | 支持创建与更新名称/描述 |
| 角色启用/禁用状态 | 已实现 | 已补齐启用接口 `POST /api/v1/roles/{roleName}/enable` |
| 角色数据范围（本部门/全部/仅自己） | 已实现（基础） | 角色模型已补齐数据范围字段并支持创建/更新/列表筛选 |
| 角色删除（已关联用户不可删） | 已实现 | 已校验角色是否被用户引用 |
| 角色复制 | 已实现 | 已提供 `POST /api/v1/roles/{roleName}/copy` |

### 8.2 权限管理功能

| 功能项 | 状态 | 进度说明 |
|---|---|---|
| 权限资源定义-菜单权限 | 部分实现 | 已有 `PermissionResource` 实体与模块资源初始化 |
| 权限资源定义-按钮权限 | 已实现（基础） | 支持按钮资源配置与分配 |
| 权限资源定义-接口/数据权限 | 已实现（基础） | 接口资源落库 + 数据资源配置与分配 |
| 给角色勾选权限 | 已实现 | 已有授予/撤销角色权限接口 |
| 权限分配全选/反选 | 部分实现 | 已提供批量分配接口，前端全选/反选待联动 |
| 树形菜单+按钮展示 | 已实现（基础） | 资源配置驱动树结构输出 |
| 权限修改后实时生效 | 部分实现 | 角色权限绑定更新后新请求可生效 |
| 在线用户重新加载权限 | 已实现（基础） | 已提供刷新接口 + 会话版本校验，待补充下线通知链路 |
| 查看角色权限 | 已实现 | 已提供按角色查询权限接口 |
| 查看用户最终权限 | 已实现 | 已提供 `GET /api/v1/permissions/users/{userId}/effective` |

### 8.3 用户与角色关联

| 功能项 | 状态 | 进度说明 |
|---|---|---|
| 给用户分配角色 | 已实现 | 用户创建/更新支持角色集合 |
| 一个用户多角色 | 已实现 | 角色字符串可存多值 |
| 权限自动合并（并集） | 已实现（查询能力） | 已提供用户维度权限并集汇总查询接口 |
| 取消用户角色 | 已实现 | 已提供用户角色解绑接口 |
| 解绑后权限立即失效 | 已实现 | 已在权限变更与解绑时刷新会话版本 |
| 按角色查看用户 | 已实现 | 已提供 `GET /api/v1/roles/{roleName}/users` 分页查询 |

### 8.4 日志与安全

| 功能项 | 状态 | 进度说明 |
|---|---|---|
| 角色操作日志 | 部分实现 | 存在统一审计链路，未形成角色操作专用查询视图 |
| 权限变更记录 | 部分实现 | 授权/撤销会进入审计链路，未提供“谁在何时改了什么”的检索接口 |

### 8.5 本次专项结论

- 角色与权限基础 CRUD/RBAC 主链路可用，但管理端体验能力不足。
- 缺口主要集中在资源模型细粒度、会话刷新与审计可检索化。
- 建议优先级：
  1. P1：菜单/按钮/数据权限模型、批量分配（全选/反选）、会话刷新机制。
  2. P1：角色操作与权限变更审计查询接口。
  3. P2：组织部门与导入导出、企业 SSO。

## 9. 角色权限能力实施清单（可直接排期）

### 9.1 Iteration A（P0，建议 5~7 人天，已完成）

| 项目 | 交付项 | 预计工作量 |
|---|---|---|
| 角色列表增强 | 新增名称/状态/创建时间筛选、分页、关键字搜索 | 2 人天 |
| 用户最终权限查询 | 新增按用户聚合权限查询接口（角色权限并集） | 1.5 人天 |
| 按角色查看用户 | 新增角色反查用户列表接口（支持分页） | 1.5 人天 |
| 测试与文档 | 单元测试、控制器测试、接口说明更新 | 1~2 人天 |

**实施状态**

- 已完成时间：2026-03-09
- 交付结论：4/4 项交付已落地（接口、应用层、处理器、测试均已覆盖）
- 验证结果：`dotnet build` 通过，`dotnet test` 全绿（679 通过，0 失败）

**接口变更清单**

- `GET /api/v1/roles`：新增查询参数 `name`、`status`、`createdFrom`、`createdTo`、`page`、`pageSize`、`keyword`
- `GET /api/v1/permissions/users/{userId}/effective`：查询用户最终权限
- `GET /api/v1/roles/{roleName}/users`：按角色查询用户列表

**应用层变更清单**

- `Insight.Application/Modules/RoleManagement/Queries/GetRoleListQuery.cs`：扩展筛选与分页字段
- 新增 `GetUserEffectivePermissionsQuery`（PermissionManagement）
- 新增 `GetRoleUsersQuery`（RoleManagement 或 UserManagement）
- 新增 `UserEffectivePermissionSummary`、`RoleUserSummary` 模型

**基础设施层变更清单**

- `GetRoleListQueryHandler`：实现筛选、分页、排序
- 新增 `GetUserEffectivePermissionsQueryHandler`
- 新增 `GetRoleUsersQueryHandler`

**数据库变更清单**

- 本迭代优先复用现有表：`RolePermissionBindings`、`UserAccounts`
- 如需性能优化，新增索引：
  - `UserAccounts(Roles)`（可选，字符串检索场景）
  - `RoleDefinitions(CreatedAt, Status)`（列表筛选场景）

**测试落地清单（Iteration A）**

- 控制器测试：`Insight.Tests/Controllers/RoleControllerTests.cs`、`Insight.Tests/Controllers/PermissionControllerTests.cs`
- 处理器测试：`Insight.Tests/Web/GetRoleListQueryHandlerTests.cs`、
  `Insight.Tests/Infrastructure/GetRoleUsersQueryHandlerTests.cs`、
  `Insight.Tests/Infrastructure/GetUserEffectivePermissionsQueryHandlerTests.cs`
- 映射测试：`Insight.Tests/Web/RequestMappingExtensionsTests.cs`

### 9.2 Iteration B（P1，建议 8~10 人天，进行中）

| 项目 | 交付项 | 预计工作量 |
|---|---|---|
| 权限资源模型升级 | 菜单/按钮/接口权限模型与层级关系 | 3 人天 |
| 权限分配增强 | 批量勾选、全选/反选、树形结构返回 | 2 人天 |
| 角色复制 | 一键复制角色及其权限绑定 | 1.5 人天 |
| 会话权限刷新 | 权限变更后在线会话刷新机制 | 1.5 人天 |
| 测试与文档 | 集成测试、迁移脚本、API 文档更新 | 1~2 人天 |

**实施状态（当前）**

- 已启动时间：2026-03-09
- 当前进度：4/5 项进入可用状态
- 当前交付：权限树查询、批量授权、角色复制、权限刷新接口已交付
- 当前交付：权限资源实体、初始化流程与树查询落库读取能力已补齐
- 当前交付：角色权限绑定已支持 `ResourceId` 链路与权限名回退解析
- 当前交付：批量授权已支持按 `ResourceKeys` 进行资源树联动分配
- 当前交付：批量授权已支持 `replace/add/remove` 三种分配模式
- 当前交付：批量授权已支持资源范围内反选（`InverseSelection`）
- 当前交付：批量授权前端交互协议文档已补齐
- 当前交付：批量授权非法 `mode` 已改为显式错误（`MODE_NOT_SUPPORTED`）
- 当前交付：授权接口已补齐权限不存在校验（`PERMISSION_NOT_FOUND`）
- 当前交付：批量授权资源范围空集已改为显式错误（`RESOURCE_SCOPE_EMPTY`）
- 当前交付：混合输入场景下错误优先级已对齐（未知权限优先返回 `PERMISSION_NOT_FOUND`）
- 当前交付：混合输入在 `replace/add/remove` 三模式行为已补齐测试矩阵验证
- 当前交付：前端全选→反选→取消勾选回放序列已补齐自动化验证
- 当前交付：批量授权控制器层错误回包契约已补齐自动化测试
- 当前交付：角色树回显→批量授权→回显一致性已补齐控制器契约测试
- 当前交付：批量授权参数边界（空请求体/空 mode/非法 mode）已补齐控制器契约测试
- 当前交付：批量授权错误码前端提示映射已补齐文档规范
- 当前交付：批量授权错误码已补齐可复制 TypeScript 映射常量示例
- 当前交付：批量授权错误码按场景分组提示策略已补齐文档示例
- 当前交付：批量授权错误展示已补齐统一前端函数签名示例（`resolveBatchGrantErrorPresentation`）
- 当前交付：权限刷新链路已支持会话版本刷新与旧会话失效校验
- 当前交付：角色启用接口已交付（`POST /api/v1/roles/{roleName}/enable`）
- 当前交付：用户角色解绑接口已交付（`POST /api/v1/users/{userId}/roles/unassign`）
- 当前交付：权限变更/角色解绑触发会话版本刷新（主动失效）
- 当前交付：按钮/数据资源配置接口已补齐
- 当前交付：角色数据范围字段已补齐并支持创建/更新/列表筛选
- 当前交付：角色/权限/登录/操作审计查询接口已补齐
- 当前交付：角色权限树已支持按角色返回勾选态（`selected/indeterminate`）用于前端全选/反选联动
- 当前交付：角色复制已保留权限绑定 `ResourceId`，补齐按钮/数据资源链路传递
- 验证结果：`dotnet build` 通过，`dotnet test` 全绿（721 通过，0 失败）

**接口变更清单**

- `GET /api/v1/permissions/tree`：返回权限树（当前模块+接口两层，后续扩展菜单+按钮）
- `POST /api/v1/permissions/roles/{roleName}/batch`：批量分配权限
- `POST /api/v1/permissions/resources`：配置权限资源（菜单/按钮/数据）
- `POST /api/v1/roles/{roleName}/enable`：启用角色
- `POST /api/v1/users/{userId}/roles/unassign`：解绑用户角色
- `POST /api/v1/roles/{roleName}/copy`：复制角色
- `POST /api/v1/permissions/refresh`：触发在线权限刷新

**应用层变更清单**

- 新增 `PermissionResourceType`（Menu/Button/Api/Data）
- 新增 `PermissionResource`、`PermissionTreeNode` 模型
- 新增 `BatchGrantRolePermissionsCommand`、`CopyRoleCommand`、`RefreshUserPermissionsCommand`
- 新增 `UpsertPermissionResourceCommand`、`PermissionResourceSummary`

**基础设施层变更清单**

- 新增批量授权、角色复制、权限刷新处理器
- 增加权限资源初始化流程并扩展权限树查询落库读取
- 增加角色权限绑定的资源标识映射与资源权限回退解析
- 批量授权处理器新增资源键输入与资源树联动权限解析
- 批量授权处理器新增 `replace/add/remove` 模式支持
- 批量授权处理器新增资源范围反选解析与范围校验
- 新增权限资源配置处理器

**数据库变更清单**

- 已新增 `PermissionResource` 实体与上下文映射（迁移脚本待补齐）
- `RolePermissionBindings` 已新增 `ResourceId` 字段映射（迁移脚本待补齐）
- 资源绑定唯一约束与层级约束待补齐

### 9.3 Iteration C（P1，建议 6~8 人天）

| 项目 | 交付项 | 预计工作量 |
|---|---|---|
| 角色操作日志查询 | 角色新增/编辑/删除/复制可检索 | 2 人天 |
| 权限变更审计查询 | 授权变更明细查询与筛选 | 2 人天 |
| 导出能力 | 审计结果导出（CSV/Excel 二选一） | 1.5 人天 |
| 测试与文档 | 集成测试与运维查询手册 | 1~2 人天 |

**接口变更清单**

- `GET /api/v1/audits/roles`：角色操作日志查询
- `GET /api/v1/audits/permissions`：权限变更日志查询
- `GET /api/v1/audits/logins`：登录审计日志查询
- `GET /api/v1/audits/operations`：操作审计日志查询
- `GET /api/v1/audits/roles/export`：角色操作日志导出
- `GET /api/v1/audits/permissions/export`：权限变更导出
- `GET /api/v1/audits/logins/export`：登录审计日志导出
- `GET /api/v1/audits/operations/export`：操作审计日志导出

**应用层变更清单**

- 新增审计查询 Query 与响应模型
- 运维手册：`docs/operations/audit-query-guide.md`

**基础设施层变更清单**

- 基于 `SecurityAuditLogs` 实现审计查询
- 增加导出服务（CSV/Excel）

**数据库变更清单**

- 可选新增投影表：`RoleAuditEntries`、`PermissionAuditEntries`（用于加速查询）

### 9.4 验收门禁（每个迭代均执行）

1. `dotnet build` 通过
2. `dotnet test` 全绿
3. 新增接口具备控制器测试、处理器测试、权限校验测试
4. 涉及迁移时，执行迁移更新与回滚验证

## 10. 未完成内容（按当前优先级）

### 10.1 P1（建议优先执行）

1. 权限资源模型升级：已补齐资源实体与树查询落库读取，待补齐按钮/数据权限分配链路。
2. 批量授权能力：已支持资源树联动、`replace/add/remove`、范围反选与角色权限树勾选态回显。
3. 角色复制能力：已提供角色复制接口，审计已补齐请求+结果快照，前端联动协议已补齐（`docs/operations/role-copy-protocol.md`）。
4. 在线权限刷新：已补齐主动下线接口与会话失效链路。
5. 审计检索能力：已补齐角色/权限/登录/操作审计查询接口与导出，支持 CSV/Excel、字段裁剪与操作者/TraceId 过滤。

### 10.2 P2（可排期）

1. 组织/部门模型与数据隔离策略：已补齐部门管理与用户部门筛选能力。
2. 批量导入导出能力（CSV/Excel）：已补齐用户导入与 CSV 导出。
3. 企业 SSO 集成能力：已补齐 HMAC 令牌校验与登录接口。
