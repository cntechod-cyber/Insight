namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 需要限流的请求接口。
/// </summary>
public interface IRateLimitedRequest
{
    /// <summary>
    /// 限流键。
    /// </summary>
    string RateLimitKey { get; }

    /// <summary>
    /// 时间窗口内允许的最大请求数。
    /// </summary>
    int MaxRequests { get; }

    /// <summary>
    /// 限流时间窗口（秒）。
    /// </summary>
    int WindowSeconds { get; }
}


