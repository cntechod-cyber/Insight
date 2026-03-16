namespace Insight.Web.Modules.PermissionManagement.Requests;

/// <summary>
/// 刷新用户权限请求模型。
/// </summary>
public sealed class RefreshUserPermissionsRequest
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;
}


