using Microsoft.AspNetCore.Authentication;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 请求头认证配置项。
/// </summary>
public sealed class HeaderAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// 认证方案名称。
    /// </summary>
    public const string SchemeName = "HeaderApiKey";

    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "Authentication";

    /// <summary>
    /// 认证密钥请求头名称。
    /// </summary>
    public string ApiKeyHeaderName { get; set; } = "X-Auth-Key";

    /// <summary>
    /// 用户标识请求头名称。
    /// </summary>
    public string UserIdHeaderName { get; set; } = "X-User-Id";

    /// <summary>
    /// 用户角色请求头名称。
    /// </summary>
    public string UserRolesHeaderName { get; set; } = "X-User-Roles";

    /// <summary>
    /// 权限会话版本请求头名称。
    /// </summary>
    public string PermissionVersionHeaderName { get; set; } = "X-Permission-Version";

    /// <summary>
    /// 会话令牌请求头名称。
    /// </summary>
    public string SessionTokenHeaderName { get; set; } = "X-Session-Token";

    /// <summary>
    /// 服务端认证密钥。
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}


