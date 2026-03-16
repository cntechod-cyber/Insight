using Insight.Application.Core.Interfaces;
using System.Collections.Concurrent;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 内存失败计数器实现。
/// </summary>
public class InMemoryFailureCounter : IFailureCounter
{
    /// <summary>
    /// 失败计数存储。
    /// </summary>
    private readonly ConcurrentDictionary<string, long> _counts = new(StringComparer.Ordinal);

    /// <summary>
    /// 递增并返回当前计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前计数。</returns>
    public Task<long> IncrementAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("计数键不能为空。", nameof(key));
        }

        long current = _counts.AddOrUpdate(key, 1, (_, existing) => existing + 1);
        return Task.FromResult(current);
    }

    /// <summary>
    /// 获取当前计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前计数。</returns>
    public Task<long> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("计数键不能为空。", nameof(key));
        }

        bool exists = _counts.TryGetValue(key, out long value);
        return Task.FromResult(exists ? value : 0L);
    }

    /// <summary>
    /// 重置计数。
    /// </summary>
    /// <param name="key">计数键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public Task ResetAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("计数键不能为空。", nameof(key));
        }

        _counts.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}



