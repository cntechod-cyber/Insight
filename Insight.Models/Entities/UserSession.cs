namespace Insight.Models.Entities;

public class UserSession : BaseEntity
{
    public string UserId { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;

    public string TokenSalt { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? UserAgent { get; set; }

    public string? ClientIp { get; set; }

    public string SessionVersion { get; set; } = string.Empty;
}
