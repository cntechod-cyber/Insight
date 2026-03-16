namespace Insight.Infrastructure.Options;

/// <summary>
/// 外部许可证授权中心配置。
/// </summary>
public sealed class ExternalLicenseAuthorityOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "ExternalLicenseAuthority";

    /// <summary>
    /// 是否启用外部授权心跳。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 外部授权中心地址。
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// 在线签发接口密钥。
    /// </summary>
    public string IssueApiKey { get; set; } = string.Empty;

    /// <summary>
    /// 外部心跳接口密钥。
    /// </summary>
    public string HeartbeatApiKey { get; set; } = string.Empty;

    /// <summary>
    /// 当前实例标识。
    /// </summary>
    public string InstanceId { get; set; } = Environment.MachineName;

    /// <summary>
    /// 请求超时时间（秒）。
    /// </summary>
    public int TimeoutSeconds { get; set; } = 10;
}