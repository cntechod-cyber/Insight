# 缓存分层与 OTel 推荐参数

更新时间：2026-03-08

## 1. 适用范围

- 缓存链路：`LicenseQueryCacheService`（L1 + L2 + Bloom）。
- 可观测性链路：`OpenTelemetryOptions`（Tracing + Metrics + Exporter）。

## 2. 环境推荐参数

| 配置项 | Dev | Test/Staging | Prod |
|---|---:|---:|---:|
| Caching:Provider | Memory | Redis | Redis |
| Caching:LicenseCacheL1TtlSeconds | 30 | 60 | 120 |
| Caching:LicenseCacheL2TtlSeconds | 120 | 300 | 600 |
| Caching:BloomFilterSize | 32768 | 131072 | 524288 |
| Caching:BloomFilterHashCount | 3 | 4 | 5 |
| OpenTelemetry:TraceSamplingRatio | 1.0 | 0.2 | 0.05 |
| OpenTelemetry:UseConsoleExporter | true | false | false |
| OpenTelemetry:UseOtlpExporter | false | true | true |
| OpenTelemetry:UseJaegerExporter | false | true | false |
| OpenTelemetry:OtlpProtocol | grpc | grpc | grpc |

## 3. 推荐说明

- L1 TTL 偏短：降低实例间不一致窗口，避免热点键长时间陈旧。
- L2 TTL 偏长：减少数据库回源频率，控制高峰时段负载。
- BloomFilterSize：建议按“预计热键数量 × 10~20”估算，再结合误判率调优。
- TraceSamplingRatio：线上优先低采样，问题排查时临时提升至 0.1~0.2。
- Jaeger 与 OTLP：测试环境可并行启用，生产环境建议统一 OTLP 收敛到后端平台。

## 4. 配置模板示例

```json
{
  "Caching": {
    "Provider": "Redis",
    "RedisConnectionString": "127.0.0.1:6379",
    "LicenseCacheL1TtlSeconds": 120,
    "LicenseCacheL2TtlSeconds": 600,
    "BloomFilterSize": 524288,
    "BloomFilterHashCount": 5
  },
  "OpenTelemetry": {
    "Enabled": true,
    "EnableTracing": true,
    "EnableMetrics": true,
    "UseConsoleExporter": false,
    "UseOtlpExporter": true,
    "OtlpEndpoint": "http://otel-collector:4317",
    "OtlpProtocol": "grpc",
    "UseJaegerExporter": false,
    "JaegerHost": "jaeger-agent",
    "JaegerPort": 6831,
    "TraceSamplingRatio": 0.05
  }
}
```
