using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

public sealed class UpdatePasswordCommand : BaseCommand, IAuthenticatedRequest
{
    public string UserId { get; init; } = string.Empty;

    public string CurrentPassword { get; init; } = string.Empty;

    public string NewPassword { get; init; } = string.Empty;

    public bool RequireAuthentication => true;
}
