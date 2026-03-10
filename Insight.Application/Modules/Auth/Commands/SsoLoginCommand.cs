using Insight.Application.Commands;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class SsoLoginCommand : BaseCommand
{
    public string Token { get; init; } = string.Empty;

    public string? UserAgent { get; init; }

    public string? ClientIp { get; init; }
}
