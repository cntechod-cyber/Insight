namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 需要幂等处理的请求接口。
/// </summary>
public interface IIdempotentRequest
{
    /// <summary>
    /// 幂等键。
    /// </summary>
    string IdempotencyKey { get; }

    /// <summary>
    /// 幂等结果缓存时长（秒）。
    /// </summary>
    int ExpirationSeconds { get; }
}


