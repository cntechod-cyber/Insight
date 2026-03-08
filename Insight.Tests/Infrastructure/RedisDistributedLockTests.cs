using FluentAssertions;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RedisDistributedLockTests
{
    [Test]
    public async Task Should_AcquireLock_When_RedisReturnsSuccess()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var database = new Mock<IDatabase>();
        database
            .Setup(x => x.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);
        multiplexer.Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = "127.0.0.1:6379" },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        await using var handle = await distributedLock.AcquireAsync(
            "resource-1",
            TimeSpan.FromSeconds(5),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnNotAcquired_When_WaitTimeIsZeroAndResourceBusy()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var database = new Mock<IDatabase>();
        database
            .Setup(x => x.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(false);
        multiplexer.Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = "127.0.0.1:6379" },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        await using var handle = await distributedLock.AcquireAsync(
            "resource-2",
            TimeSpan.FromSeconds(5),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReleaseLock_When_HandleDisposed()
    {
        var database = new Mock<IDatabase>();
        database
            .Setup(x => x.ScriptEvaluateAsync(
                It.IsAny<string>(),
                It.IsAny<RedisKey[]>(),
                It.IsAny<RedisValue[]>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create(1));
        var handle = new RedisDistributedLockHandle(database.Object, "insight:lock:resource-3", "token-1", true);

        await handle.DisposeAsync();

        database.Verify(x => x.ScriptEvaluateAsync(
            It.IsAny<string>(),
            It.IsAny<RedisKey[]>(),
            It.IsAny<RedisValue[]>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }
}
