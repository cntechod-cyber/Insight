using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 重置密码命令。
/// </summary>
public sealed class ResetPasswordCommand : BaseCommand, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 重置令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// 新密码。
    /// </summary>
    public string NewPassword { get; init; } = string.Empty;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "Auth";
}
