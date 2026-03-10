using Insight.Application.Commands;
using Insight.Application.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 用户退出登录命令。
/// </summary>
public sealed class LogoutUserCommand : BaseCommand, IAuthenticatedRequest
{
    /// <summary>
    /// 访问令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// 是否需要身份认证。
    /// </summary>
    public bool RequireAuthentication => true;
}
