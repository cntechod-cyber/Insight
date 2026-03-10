using Insight.Application.Commands;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class RequestLoginChallengeCommand : BaseCommand
{
    public string UserId { get; init; } = string.Empty;
}
