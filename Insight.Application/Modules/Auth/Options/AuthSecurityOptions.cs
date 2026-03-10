namespace Insight.Application.Modules.Auth.Options;

public sealed class AuthSecurityOptions
{
    public int MinimumPasswordLength { get; set; } = 8;

    public bool RequireLetter { get; set; } = true;

    public bool RequireDigit { get; set; } = true;

    public int MaxFailedLoginAttempts { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;

    public int SessionLifetimeHours { get; set; } = 168;

    public int ResetTokenMinutes { get; set; } = 30;

    public int RequireCaptchaAfterFailures { get; set; } = 3;

    public int CaptchaExpiresMinutes { get; set; } = 5;
}
