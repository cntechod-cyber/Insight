using Insight.Infrastructure.Modules.SystemManagement.Services;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RedisDistributedLockHandleTests
{
    [Test]
    public async Task Should_ExecuteReleaseScript_When_Acquired()
    {
        var database = new Mock<IDatabase>();
        var handle = new RedisDistributedLockHandle(database.Object, "lock-key", "lock-token", true);

        await handle.DisposeAsync();

        database.Verify(x => x.ScriptEvaluateAsync(
            It.IsAny<string>(),
            It.IsAny<RedisKey[]>(),
            It.IsAny<RedisValue[]>()), Times.Once);
    }

    [Test]
    public async Task Should_NotExecuteReleaseScript_When_NotAcquired()
    {
        var database = new Mock<IDatabase>();
        var handle = new RedisDistributedLockHandle(database.Object, "lock-key", "lock-token", false);

        await handle.DisposeAsync();

        database.Verify(x => x.ScriptEvaluateAsync(
            It.IsAny<string>(),
            It.IsAny<RedisKey[]>(),
            It.IsAny<RedisValue[]>()), Times.Never);
    }

    [Test]
    public async Task Should_OnlyExecuteReleaseScript_Once_When_DisposedTwice()
    {
        var database = new Mock<IDatabase>();
        var handle = new RedisDistributedLockHandle(database.Object, "lock-key", "lock-token", true);

        await handle.DisposeAsync();
        await handle.DisposeAsync();

        database.Verify(x => x.ScriptEvaluateAsync(
            It.IsAny<string>(),
            It.IsAny<RedisKey[]>(),
            It.IsAny<RedisValue[]>()), Times.Once);
    }
}


