namespace Insight.Web.Services.Options;

public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    public bool Enabled { get; set; } = true;

    public string ServiceName { get; set; } = "Insight.Web";

    public string ServiceVersion { get; set; } = "1.0.0";

    public bool EnableTracing { get; set; } = true;

    public bool EnableMetrics { get; set; } = true;

    public bool UseConsoleExporter { get; set; } = false;
}
