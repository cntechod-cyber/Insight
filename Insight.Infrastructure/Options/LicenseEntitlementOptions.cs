namespace Insight.Infrastructure.Options;

/// <summary>
/// 许可证授权能力校验配置项。
/// </summary>
public sealed class LicenseEntitlementOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "LicenseEntitlement";

    /// <summary>
    /// 不受许可证限制的权限前缀集合。
    /// 默认包含系统内置的用户、角色、权限管理前缀。
    /// </summary>
    public string[] ExemptPermissionPrefixes { get; set; } = ["users", "roles", "permissions"];

    /// <summary>
    /// 不受许可证限制的具体权限集合。
    /// </summary>
    public string[] ExemptPermissions { get; set; } = [];
}