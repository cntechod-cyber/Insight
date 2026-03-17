using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.Auth.Commands;

/// <summary>
/// 单点登录命令。
/// </summary>
public sealed class SsoLoginCommand : BaseCommand, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 单点登录令牌。
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// 用户代理信息。
    /// </summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// 客户端 IP 地址。
    /// </summary>
    public string? ClientIp { get; init; }

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "Auth";
}
