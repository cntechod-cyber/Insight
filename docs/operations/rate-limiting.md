# 限流策略与压测说明

## 当前策略

- 网关层：按客户端 IP 对 `/api/*` 执行固定窗口限流
- 应用层：按请求类型 + 业务限流键 + 客户端 IP 执行行为限流
- 健康端点与静态资源不参与网关限流

## 配置项

`GatewayRateLimiting` 配置节：

- `Enabled`：是否启用网关层限流
- `PermitLimit`：窗口内允许请求数
- `WindowSeconds`：窗口时长（秒）
- `QueueLimit`：排队请求数量

## 本地压测

```powershell
$env:Authentication__ApiKey = "local-rate-limit-key"
powershell -ExecutionPolicy Bypass -File ./scripts/performance/run-rate-limit-load.ps1 -BaseUrl "http://127.0.0.1:5299"
```

脚本输出字段：

- `burst_429`：触发限流次数
- `recovery_status`：等待窗口后恢复请求状态
