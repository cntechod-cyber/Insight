using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 用户登录命令。
/// </summary>
public sealed class LoginUserCommand : BaseCommand, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 用户账号标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 登录密码。
    /// </summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>
    /// 验证码令牌。
    /// </summary>
    public string? CaptchaToken { get; init; }

    /// <summary>
    /// 验证码内容。
    /// </summary>
    public string? CaptchaCode { get; init; }

    /// <summary>
    /// 用户代理信息。
    /// </summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// 客户端 IP 地址。
    /// </summary>
    public string? ClientIp { get; init; }

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Authentication;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "Auth";
}
