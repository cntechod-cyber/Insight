# 审计查询与导出手册

## 接口概览

- `GET /api/v1/audits/roles`
- `GET /api/v1/audits/permissions`
- `GET /api/v1/audits/logins`
- `GET /api/v1/audits/operations`
- `GET /api/v1/audits/roles/export`
- `GET /api/v1/audits/permissions/export`
- `GET /api/v1/audits/logins/export`
- `GET /api/v1/audits/operations/export`

## 通用查询参数

- `fromUtc`：起始时间（UTC）
- `toUtc`：结束时间（UTC）
- `keyword`：关键字，匹配 EventType/Payload
- `eventType`：事件类型前缀（如 `CreateRoleCommand`）
- `userId`：操作者用户标识（基于审计负载中的 UserId）
- `traceId`：链路追踪标识（基于审计负载中的 TraceId）
- `page`：页码，从 1 开始
- `pageSize`：每页大小，默认 20，最大 100

## 导出参数

- `fields`：导出字段裁剪，逗号分隔
- `format`：导出格式，默认 `csv`；传入 `excel` 或 `xlsx` 返回 Excel 文件（`.xls`）
- 支持字段：`Id`、`OutboxId`、`EventType`、`LoggedAtUtc`、`Payload`、`PayloadHash`、`PreviousChainHash`、`ChainHash`、`Signature`、`SignatureAlgorithm`
- 字段非法时返回错误码：`EXPORT_FIELDS_INVALID`

## 字段语义

- `Id`：审计日志主键
- `OutboxId`：对应审计 Outbox 记录标识
- `EventType`：事件类型（命令名 + 结果）
- `LoggedAtUtc`：审计落库时间（UTC）
- `Payload`：审计负载 JSON（包含 Request、Response、UserId、TraceId、OccurredAtUtc 等）
- `PayloadHash`：负载摘要
- `PreviousChainHash`：前一条链式哈希
- `ChainHash`：当前链式哈希
- `Signature`：签名摘要
- `SignatureAlgorithm`：签名算法

## 过滤说明

- `eventType` 为前缀匹配（如 `CreateRoleCommand` 匹配 `CreateRoleCommand.Succeeded`）
- `userId` / `traceId` 基于审计负载中的字段字符串匹配

## 示例

角色操作查询：

```http
GET /api/v1/audits/roles?eventType=CreateRoleCommand&fromUtc=2026-03-01T00:00:00Z&toUtc=2026-03-10T00:00:00Z
```

角色操作导出（按操作者与 TraceId）：

```http
GET /api/v1/audits/roles/export?userId=u-001&traceId=trace-001&fields=EventType,LoggedAtUtc,Payload
```

权限变更导出（字段裁剪）：

```http
GET /api/v1/audits/permissions/export?fields=EventType,LoggedAtUtc,Payload&keyword=GrantRolePermission
```

权限变更导出（按事件类型与时间范围）：

```http
GET /api/v1/audits/permissions/export?eventType=BatchGrantRolePermissionsCommand&fromUtc=2026-03-01T00:00:00Z&toUtc=2026-03-10T00:00:00Z
```

登录审计查询（按用户与事件类型）：

```http
GET /api/v1/audits/logins?userId=u-001&eventType=LoginUserCommand
```

登录审计导出（字段裁剪）：

```http
GET /api/v1/audits/logins/export?fields=EventType,LoggedAtUtc,Payload&keyword=LoginUserCommand
```

操作日志查询（按事件类型与操作者）：

```http
GET /api/v1/audits/operations?eventType=CreateUserCommand&userId=u-001
```

操作日志导出（Excel）：

```http
GET /api/v1/audits/operations/export?format=excel&fields=EventType,LoggedAtUtc,Payload
```

权限变更导出（Excel）：

```http
GET /api/v1/audits/permissions/export?format=excel&fields=EventType,LoggedAtUtc,Payload
```
