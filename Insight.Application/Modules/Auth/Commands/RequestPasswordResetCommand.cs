using Insight.Application.Core.Messaging.Commands;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 发起密码重置请求命令。
/// </summary>
public sealed class RequestPasswordResetCommand : BaseCommand
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;
}


