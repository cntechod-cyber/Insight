namespace Insight.Web.Models;

public sealed class LoginRequest
{
    public string UserId { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string? CaptchaToken { get; init; }

    public string? CaptchaCode { get; init; }
}
