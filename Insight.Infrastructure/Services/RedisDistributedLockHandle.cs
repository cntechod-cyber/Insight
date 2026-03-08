using Insight.Application.Interfaces;
using StackExchange.Redis;

namespace Insight.Infrastructure.Services;

public sealed class RedisDistributedLockHandle : IDistributedLockHandle
{
    private const string ReleaseScript = """
        if redis.call('get', KEYS[1]) == ARGV[1] then
            return redis.call('del', KEYS[1])
        else
            return 0
        end
        """;

    private readonly IDatabase _database;
    private readonly RedisKey _lockKey;
    private readonly RedisValue _lockToken;
    private bool _disposed;

    public RedisDistributedLockHandle(IDatabase database, RedisKey lockKey, RedisValue lockToken, bool isAcquired)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _lockKey = lockKey;
        _lockToken = lockToken;
        IsAcquired = isAcquired;
    }

    public bool IsAcquired { get; }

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
