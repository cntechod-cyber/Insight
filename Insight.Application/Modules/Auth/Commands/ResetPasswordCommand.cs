using Insight.Application.Commands;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class ResetPasswordCommand : BaseCommand
{
    public string UserId { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;

    public string NewPassword { get; init; } = string.Empty;
}
