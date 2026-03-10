using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class LoginUserCommand : BaseCommand
{
    public string UserId { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string? CaptchaToken { get; init; }

    public string? CaptchaCode { get; init; }

    public string? UserAgent { get; init; }

    public string? ClientIp { get; init; }
}
