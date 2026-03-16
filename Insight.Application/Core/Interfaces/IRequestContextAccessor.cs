namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 请求上下文访问器接口。
/// </summary>
public interface IRequestContextAccessor
{
    /// <summary>
    /// 指示当前请求是否通过认证。
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// 当前请求的用户标识。
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// 当前请求的角色集合。
    /// </summary>
    IReadOnlyCollection<string> Roles { get; }

    /// <summary>
    /// 当前请求的权限会话版本。
    /// </summary>
    string? SessionPermissionVersion { get; }

    /// <summary>
    /// 当前请求的追踪标识。
    /// </summary>
    string TraceId { get; }
}


