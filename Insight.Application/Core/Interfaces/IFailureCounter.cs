namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 失败计数器接口。
/// </summary>
public interface IFailureCounter
{
    /// <summary>
    /// 递增并返回当前计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前计数。</returns>
    Task<long> IncrementAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取当前计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前计数。</returns>
    Task<long> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// 重置计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task ResetAsync(string key, CancellationToken cancellationToken = default);
}


