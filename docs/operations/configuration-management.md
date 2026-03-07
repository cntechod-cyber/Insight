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

- 启动就绪检查会校验连接串、认证密钥、数据库可达性、关键依赖注册与文件完整性
- 缺少关键配置时，`/health/ready` 返回不可用
