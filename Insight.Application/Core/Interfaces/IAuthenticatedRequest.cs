namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 需要认证的请求接口。
/// </summary>
public interface IAuthenticatedRequest
{
    /// <summary>
    /// 是否要求已认证用户。
    /// </summary>
    bool RequireAuthentication { get; }
}


