# 健康探针运行说明

## 端点语义

- `/health/live`：进程存活探针，不依赖外部资源
- `/health/ready`：就绪探针，校验关键配置与依赖
- `/health`：默认映射到 ready 语义

## 本地执行探针冒烟

```powershell
$env:Authentication__ApiKey = "local-health-probe-key"
powershell -ExecutionPolicy Bypass -File ./scripts/health/smoke-health-probes.ps1 -BaseUrl "http://127.0.0.1:5099"
```

## CI 执行策略

- CI 在测试后执行健康探针冒烟脚本
- 未通过时流水线失败，阻止后续发布流程
