namespace Insight.Application.Modules.Auth.Options;

/// <summary>
/// 单点登录配置。
/// </summary>
public sealed class SsoOptions
{
    /// <summary>
    /// 是否启用单点登录。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 共享密钥。
    /// </summary>
    public string SharedSecret { get; set; } = string.Empty;

    /// <summary>
    /// 令牌有效期（分钟）。
    /// </summary>
    public int TokenLifetimeMinutes { get; set; } = 10;
}
