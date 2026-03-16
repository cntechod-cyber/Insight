namespace Insight.Web.Core.Observability;

/// <summary>
/// 启动安全配置项。
/// </summary>
public sealed class StartupSecurityOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "StartupSecurity";

    /// <summary>
    /// 是否在非开发环境强制校验 API Key 安全策略。
    /// </summary>
    public bool EnforceStrictApiKeyInNonDevelopment { get; set; } = true;

    /// <summary>
    /// API Key 允许的最小长度。
    /// </summary>
    public int MinimumApiKeyLength { get; set; } = 16;

    /// <summary>
    /// 禁止使用的弱口令 API Key 列表。
    /// </summary>
    public List<string> DisallowedApiKeys { get; set; } = new()
    {
        "changeme",
        "your-api-key",
        "default-api-key",
        "insight-dev-api-key"
    };
}


