using Insight.Application.Core.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 组合策略测试请求，声明角色与权限双重要求。
/// </summary>
public sealed class CombinedPolicyRequest : IAuthorizedRequest, IRequiredPermissionRequest
{
    /// <summary>
    /// 获取请求所需角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 获取请求所需权限集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.read" };
}


