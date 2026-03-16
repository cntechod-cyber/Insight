namespace Insight.Web.Core.Observability;

/// <summary>
/// API 版本治理配置项。
/// </summary>
public sealed class ApiVersioningOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "ApiVersioning";

    /// <summary>
    /// API 版本请求头名称。
    /// </summary>
    public string HeaderName { get; set; } = "X-API-Version";

    /// <summary>
    /// API 版本查询参数名称。
    /// </summary>
    public string QueryParameterName { get; set; } = "api-version";

    /// <summary>
    /// 默认 API 版本。
    /// </summary>
    public string DefaultVersion { get; set; } = "1.0";

    /// <summary>
    /// 支持的 API 版本列表。
    /// </summary>
    public List<string> SupportedVersions { get; set; } = new() { "1.0" };

    /// <summary>
    /// 已弃用 API 版本列表。
    /// </summary>
    public List<string> DeprecatedVersions { get; set; } = new();

    /// <summary>
    /// 弃用版本的下线时间（UTC）。
    /// </summary>
    public string SunsetUtc { get; set; } = string.Empty;
}


