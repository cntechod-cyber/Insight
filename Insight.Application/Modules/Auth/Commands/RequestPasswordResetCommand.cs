using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 发起密码重置请求命令。
/// </summary>
public sealed class RequestPasswordResetCommand : BaseCommand, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "Auth";
}
