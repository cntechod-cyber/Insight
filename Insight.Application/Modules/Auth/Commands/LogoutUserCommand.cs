using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class LogoutUserCommand : BaseCommand, IAuthenticatedRequest
{
    public string Token { get; init; } = string.Empty;

    public bool RequireAuthentication => true;
}
