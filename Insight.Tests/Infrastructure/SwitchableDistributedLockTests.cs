using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class SwitchableDistributedLockTests
{
    [Test]
    public async Task Should_UseMemoryLock_When_ProviderIsMemory()
    {
        var service = new SwitchableDistributedLock(
            new InMemoryDistributedLock(),
            new CachingProviderSettings { Provider = "Memory" },
            new Mock<ILogger<SwitchableDistributedLock>>().Object);

        await using var handle = await service.AcquireAsync(
            "lock-memory",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
    }

    [Test]
    public async Task Should_UseRedisLock_When_ProviderIsRedisAndRedisExists()
    {
        var redisLock = new Mock<IRedisDistributedLock>();
        redisLock
            .Setup(x => x.AcquireAsync(
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(true));

        var service = new SwitchableDistributedLock(
            new InMemoryDistributedLock(),
            new CachingProviderSettings { Provider = "Redis" },
            new Mock<ILogger<SwitchableDistributedLock>>().Object,
            redisLock.Object);

        await using var handle = await service.AcquireAsync(
            "lock-redis",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
        redisLock.Verify(x => x.AcquireAsync(
            It.IsAny<string>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_FallbackToMemoryLock_When_ProviderIsRedisButRedisMissing()
    {
        var service = new SwitchableDistributedLock(
            new InMemoryDistributedLock(),
            new CachingProviderSettings { Provider = "Redis" },
            new Mock<ILogger<SwitchableDistributedLock>>().Object);

        await using var firstHandle = await service.AcquireAsync(
            "lock-fallback",
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);
        await using var secondHandle = await service.AcquireAsync(
            "lock-fallback",
            TimeSpan.FromSeconds(5),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        firstHandle.IsAcquired.Should().BeTrue();
        secondHandle.IsAcquired.Should().BeFalse();
    }

}
