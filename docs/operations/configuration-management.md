# 配置管理与环境覆盖说明

## 配置层级

应用使用以下覆盖顺序（后者覆盖前者）：

1. `appsettings.json`
2. `appsettings.{Environment}.json`
3. 环境变量
4. 启动参数

## 敏感配置外置

以下配置不应写入仓库中的 json 文件，统一通过环境变量注入：

- `Authentication__ApiKey`
- `Caching__RedisConnectionString`
- `ConnectionStrings__DefaultConnection`
- `AuditMessageQueue__RabbitMqConnectionString`
- `OpenTelemetry__UseConsoleExporter`（建议仅开发环境开启）

## 环境示例

### Development

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Authentication__ApiKey = "insight-dev-api-key"
dotnet run --project Insight.Web/Insight.Web.csproj
```

### Test

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Test"
$env:Authentication__ApiKey = "insight-test-api-key"
dotnet test
```

## 校验策略

- 启动就绪检查会校验连接串、认证密钥、数据库可达性、关键依赖注册、API 版本策略与文件完整性
- 缺少关键配置时，`/health/ready` 返回不可用，错误描述使用 `critical:<category>:<message>` 统一格式
- 就绪检查返回结构化数据字段：`failure_count`、`critical_count`、`categories`、`failures`

## 启动安全分级策略

- 开发环境：启动安全校验仅告警不阻断，便于本地调试
- 非开发环境：
  - `StartupSecurity:EnforceStrictApiKeyInNonDevelopment=true` 时，发现弱配置会阻断启动
  - `StartupSecurity:EnforceStrictApiKeyInNonDevelopment=false` 时，仅输出告警
- API Key 校验项：
  - 必填校验
  - 最小长度校验（`StartupSecurity:MinimumApiKeyLength`）
  - 弱口令黑名单校验（`StartupSecurity:DisallowedApiKeys`）

## 生产建议

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:Authentication__ApiKey = "<strong-random-key>"
$env:StartupSecurity__EnforceStrictApiKeyInNonDevelopment = "true"
$env:StartupSecurity__MinimumApiKeyLength = "24"
dotnet run --project Insight.Web/Insight.Web.csproj
```

## 故障排查

- 启动失败并出现 `startup security validation failed`：
  - 检查 `Authentication__ApiKey` 是否为空、过短或命中黑名单
  - 检查 `StartupSecurity` 相关环境变量是否按预期生效
- `/health/ready` 返回 503：
  - 查看响应中的 `failures` 与 `categories` 字段定位具体失败项
  - 优先处理 `critical:config`、`critical:secret`、`critical:database` 类别
- 本地未看到 Trace/Span 输出：
  - 检查 `OpenTelemetry__Enabled`、`OpenTelemetry__EnableTracing` 与 `OpenTelemetry__UseConsoleExporter` 是否开启
  - 开发环境建议将 `OpenTelemetry__UseConsoleExporter=true` 后重新启动服务
