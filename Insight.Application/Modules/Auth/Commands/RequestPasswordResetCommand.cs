using Insight.Application.Commands;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class RequestPasswordResetCommand : BaseCommand
{
    public string UserId { get; init; } = string.Empty;
}
