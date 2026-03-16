using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class SwitchableDistributedLockTests
{
    [Test]
    public async Task Should_UseRedisDistributedLock_When_Configured()
    {
        var memoryLock = new InMemoryDistributedLock();
        var settings = new CachingProviderSettings { Provider = "Redis" };
        var logger = new Mock<ILogger<SwitchableDistributedLock>>();
        var redisLock = new Mock<IRedisDistributedLock>();
        redisLock.Setup(x => x.AcquireAsync("resource-redis", It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(true));
        var service = new SwitchableDistributedLock(memoryLock, settings, logger.Object, redisLock.Object);

        IDistributedLockHandle handle = await service.AcquireAsync("resource-redis", TimeSpan.FromSeconds(1), TimeSpan.Zero, TimeSpan.Zero, CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
        redisLock.Verify(x => x.AcquireAsync("resource-redis", It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_FallbackToMemory_When_RedisMissing()
    {
        var memoryLock = new InMemoryDistributedLock();
        var settings = new CachingProviderSettings { Provider = "Redis" };
        var logger = new Mock<ILogger<SwitchableDistributedLock>>();
        var service = new SwitchableDistributedLock(memoryLock, settings, logger.Object);

        await using IDistributedLockHandle handle = await service.AcquireAsync("resource-memory", TimeSpan.FromSeconds(1), TimeSpan.Zero, TimeSpan.Zero, CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Redis")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public async Task Should_UseMemoryDistributedLock_When_ProviderIsNotRedis()
    {
        var memoryLock = new InMemoryDistributedLock();
        var settings = new CachingProviderSettings { Provider = "Memory" };
        var logger = new Mock<ILogger<SwitchableDistributedLock>>();
        var redisLock = new Mock<IRedisDistributedLock>();
        var service = new SwitchableDistributedLock(memoryLock, settings, logger.Object, redisLock.Object);

        await using IDistributedLockHandle handle = await service.AcquireAsync("resource-memory-default", TimeSpan.FromSeconds(1), TimeSpan.Zero, TimeSpan.Zero, CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
        redisLock.Verify(x => x.AcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}


