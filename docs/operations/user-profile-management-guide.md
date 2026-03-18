# 用户扩展资料模块接入说明

更新时间：2026-03-18  
适用范围：`Insight.Web`、`Insight.Application`、`Insight.Infrastructure` 中用户扩展资料能力

## 1. 模块目标

用户扩展资料模块用于解决以下问题：

- 不同业务模块需要不同用户资料字段。
- 相同语义字段只存一份，避免重复存储。
- 模块读取资料时受字段授权限制，不能无限制获取全部资料。
- 删除资料前检查引用，避免业务仍在使用时被误删。

当前已经完成最小可用版本，支持：

- 标准字段定义
- 模块字段授权
- 模块字段别名映射
- 字段目录查询
- 分组与排序
- 必填、长度、正则、选项值校验
- 资料写入与读取
- 敏感字段脱敏读取
- 更新历史留痕
- 逻辑删除
- 引用登记与删除前检查
- 默认种子字段初始化

## 2. 当前默认种子

系统启动后会自动初始化以下最小字段：

| 标准字段编码 | 显示名 | 分组 | 说明 |
|---|---|---|---|
| `mobile_phone` | 手机号 | `Contact` | 敏感字段，11 位手机号 |
| `wechat_id` | 微信号 | `Contact` | 普通文本 |
| `qq_number` | QQ | `Contact` | 数字字符串 |
| `contact_address` | 联系地址 | `Address` | 多行文本 |
| `customer_level` | 客户等级 | `Business` | 选项值：`A/B/C` |

默认同时初始化：

- 模块 `UserManagement` 对以上字段的读写授权
- 模块别名 `phone_number -> mobile_phone`

代码位置：

- `Insight.Infrastructure/Modules/UserProfileManagement/Services/UserProfileSeedInitializer.cs`

## 3. 接口总览

统一控制器：

- `POST /api/v1/user-profiles/fields`
- `POST /api/v1/user-profiles/grants`
- `POST /api/v1/user-profiles/aliases`
- `POST /api/v1/user-profiles/references`
- `PUT /api/v1/user-profiles/{userId}/fields/{fieldCode}`
- `DELETE /api/v1/user-profiles/{userId}/fields/{fieldCode}`
- `GET /api/v1/user-profiles/{userId}?moduleName=...&fieldCodes=...`
- `GET /api/v1/user-profiles/catalog?moduleName=...&writableOnly=false`

控制器位置：

- `Insight.Web/Modules/UserProfileManagement/Controllers/Api/UserProfileController.cs`

## 4. 推荐接入顺序

### 4.1 第一步：定义标准字段

用于定义全局唯一语义字段。

示例请求：

```json
POST /api/v1/user-profiles/fields
{
  "fieldCode": "customer_source",
  "displayName": "客户来源",
  "valueType": "Text",
  "isSensitive": false,
  "isEnabled": true,
  "isRequired": false,
  "maxLength": 32,
  "regexPattern": null,
  "optionItems": ["Online", "Referral", "Store"],
  "groupName": "Business",
  "sortOrder": 10,
  "description": "客户来源渠道"
}
```

适用场景：

- 新增全系统统一语义字段
- 配置字段分组、排序、规则、选项值

### 4.2 第二步：为业务模块授予字段权限

用于限制某模块能否读取或写入某字段。

示例请求：

```json
POST /api/v1/user-profiles/grants
{
  "consumerModuleName": "CRM",
  "fieldCode": "customer_source",
  "canRead": true,
  "canWrite": true,
  "isEnabled": true
}
```

### 4.3 第三步：按需配置模块别名

如果模块不想直接使用标准字段编码，可以配置别名。

示例请求：

```json
POST /api/v1/user-profiles/aliases
{
  "consumerModuleName": "CRM",
  "aliasCode": "source",
  "fieldCode": "customer_source",
  "isEnabled": true
}
```

说明：

- 模块可以对外使用 `source`
- 底层仍统一存储到 `customer_source`

### 4.4 第四步：读取字段目录，动态渲染表单

前端或业务模块应优先读取目录，而不是写死字段。

示例请求：

```http
GET /api/v1/user-profiles/catalog?moduleName=CRM&writableOnly=false
```

返回内容包含：

- 请求字段名
- 标准字段名
- 显示名
- 值类型
- 是否敏感
- 是否可读
- 是否可写
- 分组名称
- 排序号
- 规则信息
- 选项值列表

### 4.5 第五步：写入用户资料值

示例请求：

```json
PUT /api/v1/user-profiles/U1001/fields/source
{
  "consumerModuleName": "CRM",
  "value": "Referral"
}
```

说明：

- `source` 可以是模块别名
- 系统会自动解析到标准字段
- 写入时会校验必填、长度、正则和选项值

### 4.6 第六步：按模块受限读取用户资料

示例请求：

```http
GET /api/v1/user-profiles/U1001?moduleName=CRM&fieldCodes=source,mobile_phone
```

当前返回项包含：

- `RequestedFieldCode`
- `FieldCode`
- `DisplayName`
- `Value`
- `IsSensitive`
- `IsMasked`
- `CanWrite`
- `SourceKind`

说明：

- 未授权字段不会返回
- 敏感字段在权限不足时会脱敏
- 返回中同时保留请求字段名和标准字段名，方便前端展示与回写

### 4.7 第七步：业务引用登记

如果业务数据依赖某个资料值，建议主动登记引用。

示例请求：

```json
POST /api/v1/user-profiles/references
{
  "consumerModuleName": "CRM",
  "userId": "U1001",
  "fieldCode": "source",
  "businessType": "Customer",
  "businessId": "CUST-1001"
}
```

作用：

- 删除资料前会检查引用
- 若仍被引用，将拒绝删除

### 4.8 第八步：删除用户资料值

示例请求：

```json
DELETE /api/v1/user-profiles/U1001/fields/source
{
  "consumerModuleName": "CRM"
}
```

删除行为说明：

- 会先写历史记录
- 执行逻辑删除，不做物理删除
- 如果仍存在引用，返回 `USER_PROFILE_VALUE_IN_USE`

## 5. 最小接入范式

推荐所有业务模块按以下模式接入：

1. 先定义标准字段。
2. 再为模块分配字段授权。
3. 如有需要配置字段别名。
4. 前端先查字段目录，再动态渲染表单。
5. 业务写值时只传模块名和字段名。
6. 业务删除前先解除引用，或确认无引用。

## 6. 当前返回与治理规则

### 6.1 读取治理

- 读取必须带 `moduleName`
- 只返回当前模块已授权字段
- 敏感字段支持脱敏输出
- 返回字段元信息，前端可直接判断是否可编辑

### 6.2 删除治理

- 删除前检查引用
- 删除写历史
- 删除为逻辑删除

### 6.3 去重治理

- 相同语义字段只定义一个标准字段
- 不同模块通过别名映射到同一标准字段
- 底层只存一份值

## 7. 已知边界

当前最小版本尚未覆盖以下增强能力：

- 数值、日期、布尔、JSON 地址等更细值类型
- 引用解除接口与自动引用生命周期管理
- 敏感字段加密存储
- 审批删除
- 更细粒度导出控制
- 字段定义停用/查询管理全套接口

这些能力建议在后续迭代中逐步补齐，不影响当前最小版接入。

## 8. 数据库落地

迁移文件已生成：

- `Insight.Infrastructure/Migrations/20260318020906_AddUserProfileManagement.cs`

执行方式参考：

- `docs/operations/database-migrations.md`

## 9. 关键代码位置

- 控制器：`Insight.Web/Modules/UserProfileManagement/Controllers/Api/UserProfileController.cs`
- 请求模型：`Insight.Web/Modules/UserProfileManagement/Requests`
- 查询与命令：`Insight.Application/Modules/UserProfileManagement`
- 处理器：`Insight.Infrastructure/Modules/UserProfileManagement/Handlers`
- 数据上下文：`Insight.Infrastructure/Core/Data/AppDbContext.cs`
- 迁移目录：`Insight.Infrastructure/Migrations`
- 种子初始化：`Insight.Infrastructure/Modules/UserProfileManagement/Services/UserProfileSeedInitializer.cs`
