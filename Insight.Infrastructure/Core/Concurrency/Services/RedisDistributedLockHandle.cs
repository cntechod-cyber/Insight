using Insight.Application.Core.Interfaces;
using StackExchange.Redis;

namespace Insight.Infrastructure.Core.Concurrency.Services;

/// <summary>
/// Redis 分布式锁句柄，实现锁释放与资源清理。
/// </summary>
public sealed class RedisDistributedLockHandle : IDistributedLockHandle
{
    /// <summary>
    /// 仅在锁值匹配时删除键的 Lua 脚本。
    /// </summary>
    private const string ReleaseScript = """
        if redis.call('get', KEYS[1]) == ARGV[1] then
            return redis.call('del', KEYS[1])
        else
            return 0
        end
        """;

    /// <summary>
    /// Redis 数据库实例。
    /// </summary>
    private readonly IDatabase _database;
    /// <summary>
    /// 锁键标识。
    /// </summary>
    private readonly RedisKey _lockKey;
    /// <summary>
    /// 锁令牌，用于确保仅释放当前持有的锁。
    /// </summary>
    private readonly RedisValue _lockToken;
    /// <summary>
    /// 释放状态标识，防止重复释放。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// 初始化 Redis 分布式锁句柄实例。
    /// </summary>
    /// <param name="database">Redis 数据库实例。</param>
    /// <param name="lockKey">锁键。</param>
    /// <param name="lockToken">锁令牌。</param>
    /// <param name="isAcquired">是否成功获取锁。</param>
    public RedisDistributedLockHandle(IDatabase database, RedisKey lockKey, RedisValue lockToken, bool isAcquired)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _lockKey = lockKey;
        _lockToken = lockToken;
        IsAcquired = isAcquired;
    }

    /// <summary>
    /// 获取一个值，指示当前句柄是否成功获取到锁。
    /// </summary>
    public bool IsAcquired { get; }

    /// <summary>
    /// 异步释放锁并清理句柄资源。
    /// </summary>
    /// <returns>表示异步释放操作的任务值。</returns>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (!IsAcquired)
        {
            return;
        }

        await _database.ScriptEvaluateAsync(
            ReleaseScript,
            new[] { _lockKey },
            new[] { _lockToken });
    }
}



