namespace Insight.Web.Services.Options;

/// <summary>
/// OpenTelemetry 配置选项。
/// </summary>
public sealed class OpenTelemetryOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "OpenTelemetry";

    /// <summary>
    /// 是否启用 OpenTelemetry。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 服务名称。
    /// </summary>
    public string ServiceName { get; set; } = "Insight.Web";

    /// <summary>
    /// 服务版本。
    /// </summary>
    public string ServiceVersion { get; set; } = "1.0.0";

    /// <summary>
    /// 是否启用 Tracing。
    /// </summary>
    public bool EnableTracing { get; set; } = true;

    /// <summary>
    /// 是否启用 Metrics。
    /// </summary>
    public bool EnableMetrics { get; set; } = true;

    /// <summary>
    /// 是否启用 Console Exporter。
    /// </summary>
    public bool UseConsoleExporter { get; set; } = false;

    /// <summary>
    /// 是否启用 OTLP Exporter。
    /// </summary>
    public bool UseOtlpExporter { get; set; }

    /// <summary>
    /// OTLP 导出端点。
    /// </summary>
    public string OtlpEndpoint { get; set; } = "http://localhost:4317";

    /// <summary>
    /// OTLP 协议，支持 grpc 或 http/protobuf。
    /// </summary>
    public string OtlpProtocol { get; set; } = "grpc";

    /// <summary>
    /// 是否启用 Jaeger Exporter。
    /// </summary>
    public bool UseJaegerExporter { get; set; }

    /// <summary>
    /// Jaeger Agent 主机名。
    /// </summary>
    public string JaegerHost { get; set; } = "localhost";

    /// <summary>
    /// Jaeger Agent 端口。
    /// </summary>
    public int JaegerPort { get; set; } = 6831;

    /// <summary>
    /// 追踪采样比例，范围 0 到 1。
    /// </summary>
    public double TraceSamplingRatio { get; set; } = 1.0d;
}
