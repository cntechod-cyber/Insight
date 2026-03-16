using Insight.Application.Core.Messaging.Commands;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 请求登录验证码命令。
/// </summary>
public sealed class RequestLoginChallengeCommand : BaseCommand
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;
}


