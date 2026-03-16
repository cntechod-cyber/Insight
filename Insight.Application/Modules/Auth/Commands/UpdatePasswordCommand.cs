using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 更新密码命令。
/// </summary>
public sealed class UpdatePasswordCommand : BaseCommand, IAuthenticatedRequest
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 当前密码。
    /// </summary>
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>
    /// 新密码。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;

    /// <summary>
    /// 是否需要身份认证。
    /// </summary>
    public bool RequireAuthentication => true;
}


