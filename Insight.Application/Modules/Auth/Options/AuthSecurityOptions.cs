namespace Insight.Application.Modules.Auth.Options;

/// <summary>
/// 身份认证安全策略配置。
/// </summary>
public sealed class AuthSecurityOptions
{
    /// <summary>
    /// 密码最小长度。
    /// </summary>
    public int MinimumPasswordLength { get; set; } = 8;

    /// <summary>
    /// 是否要求包含字母。
    /// </summary>
    public bool RequireLetter { get; set; } = true;

    /// <summary>
    /// 是否要求包含数字。
    /// </summary>
    public bool RequireDigit { get; set; } = true;

    /// <summary>
    /// 最大连续失败登录次数。
    /// </summary>
    public int MaxFailedLoginAttempts { get; set; } = 5;

    /// <summary>
    /// 锁定时长（分钟）。
    /// </summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>
    /// 会话有效期（小时）。
    /// </summary>
    public int SessionLifetimeHours { get; set; } = 168;

    /// <summary>
    /// 重置令牌有效期（分钟）。
    /// </summary>
    public int ResetTokenMinutes { get; set; } = 30;

    /// <summary>
    /// 失败次数达到阈值后要求验证码。
    /// </summary>
    public int RequireCaptchaAfterFailures { get; set; } = 3;

    /// <summary>
    /// 验证码有效期（分钟）。
    /// </summary>
    public int CaptchaExpiresMinutes { get; set; } = 5;

    /// <summary>
    /// 是否在接口响应中返回敏感认证凭据（仅建议本地调试开启）。
    /// </summary>
    public bool ExposeSensitiveAuthArtifactsInResponse { get; set; } = false;
}
