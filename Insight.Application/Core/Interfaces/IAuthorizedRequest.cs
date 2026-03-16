namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 需要授权的请求接口。
/// </summary>
public interface IAuthorizedRequest
{
    /// <summary>
    /// 执行请求所需角色集合。
    /// </summary>
    IReadOnlyCollection<string> RequiredRoles { get; }
}


