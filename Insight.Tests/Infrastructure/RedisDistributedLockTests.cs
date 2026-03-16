using FluentAssertions;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RedisDistributedLockTests
{
    [Test]
    public void Should_ThrowException_When_ResourceIsInvalid()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = "127.0.0.1:6379" },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        Func<Task> action = () => distributedLock.AcquireAsync(
            " ",
            TimeSpan.FromSeconds(5),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        action.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public void Should_ThrowException_When_ExpiryIsInvalid()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = "127.0.0.1:6379" },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        Func<Task> action = () => distributedLock.AcquireAsync(
            "resource-expiry",
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        action.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Should_ThrowException_When_RedisConnectionStringMissing()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = string.Empty },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        Func<Task> action = () => distributedLock.AcquireAsync(
            "resource-connection",
            TimeSpan.FromSeconds(5),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        action.Should().ThrowAsync<InvalidOperationException>();
    }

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
    public async Task Should_ReturnNotAcquired_When_WaitTimeElapsedAndResourceBusy()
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
            "resource-timeout",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(30),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeFalse();
        database.Verify(x => x.StringSetAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<RedisValue>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.AtLeast(2));
    }

    [Test]
    public async Task Should_AcquireLockAfterRetry_When_RedisReturnsSuccessOnSecondAttempt()
    {
        var multiplexer = new Mock<IConnectionMultiplexer>();
        var database = new Mock<IDatabase>();
        database
            .SetupSequence(x => x.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(false)
            .ReturnsAsync(true);
        multiplexer.Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var distributedLock = new RedisDistributedLock(
            multiplexer.Object,
            new CachingProviderSettings { Provider = "Redis", RedisConnectionString = "127.0.0.1:6379" },
            new Mock<ILogger<RedisDistributedLock>>().Object);

        await using var handle = await distributedLock.AcquireAsync(
            "resource-retry",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
        database.Verify(x => x.StringSetAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<RedisValue>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.Exactly(2));
    }

    [Test]
    public void Should_ThrowException_When_CancelledDuringRetryDelay()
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
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.CancelAfter(20);

        Func<Task> action = () => distributedLock.AcquireAsync(
            "resource-cancel",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(1),
            TimeSpan.FromMilliseconds(100),
            cancellationTokenSource.Token);

        action.Should().ThrowAsync<OperationCanceledException>();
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


