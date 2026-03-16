namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 需要权限校验的请求接口。
/// </summary>
public interface IRequiredPermissionRequest
{
    /// <summary>
    /// 执行请求所需权限集合。
    /// </summary>
    IReadOnlyCollection<string> RequiredPermissions { get; }
}


