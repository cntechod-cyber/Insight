// @file rate-limit-behavior-tests.cs
// @description 限流行为单元测试。

using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 限流行为测试。
/// </summary>
[TestFixture]
public class RateLimitBehaviorTests
{
    /// <summary>
    /// 测试限流行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<TestRequest, string>>>();
        var behavior = new RateLimitBehavior<TestRequest, string>(logger.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    /// <summary>
    /// 测试超过限流阈值时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_ExceedMaxRequests()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RateLimitState(1, DateTime.UtcNow));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("u1");
        request.SetupGet(x => x.MaxRequests).Returns(1);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object);

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_RateLimitConfigInvalid()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("u1");
        request.SetupGet(x => x.MaxRequests).Returns(0);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("RATE_LIMIT_CONFIG_INVALID");
    }

    [Test]
    public async Task Should_ResetCounter_When_WindowExpired()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RateLimitState(9, DateTime.UtcNow.AddSeconds(-90)));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("u1");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(request.Object, next, CancellationToken.None);

        result.Should().Be("ok");
        called.Should().BeTrue();
        cacheService.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.Is<RateLimitState>(s => s.Count == 1),
                It.IsAny<TimeSpan?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Should_AllowRequest_When_CountEqualsMaxAfterIncrement()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RateLimitState(1, DateTime.UtcNow));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("u1");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(request.Object, next, CancellationToken.None);

        result.Should().Be("ok");
        called.Should().BeTrue();
        cacheService.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.Is<RateLimitState>(s => s.Count == 2),
                It.IsAny<TimeSpan?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Should_UseClientIpInCacheKey_When_AccessorProvided()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RateLimitState?)null);
        var clientIpAccessor = new Mock<IClientIpAccessor>();
        clientIpAccessor.SetupGet(x => x.ClientIp).Returns("10.0.0.7");
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("system-recover");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object, clientIpAccessor.Object);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        cacheService.Verify(
            x => x.GetAsync<RateLimitState>(
                It.Is<string>(k => k.Contains("system-recover") && k.Contains("ip:10.0.0.7")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Should_UseUnknownIp_When_AccessorUnavailable()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RateLimitState?)null);
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("system-recover");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        cacheService.Verify(
            x => x.GetAsync<RateLimitState>(
                It.Is<string>(k => k.Contains("system-recover") && k.Contains("ip:unknown")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Should_UseDistributedLock_When_DistributedLockProvided()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RateLimitState?)null);
        var clientIpAccessor = new Mock<IClientIpAccessor>();
        clientIpAccessor.SetupGet(x => x.ClientIp).Returns("10.0.0.8");
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(true));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("system-recover");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(
            logger.Object,
            cacheService.Object,
            clientIpAccessor.Object,
            distributedLock.Object);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        distributedLock.Verify(
            x => x.AcquireAsync(
                It.Is<string>(k => k.Contains("rate-limit:lock:rate-limit:")),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Should_ThrowException_When_DistributedLockNotAcquired()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        var clientIpAccessor = new Mock<IClientIpAccessor>();
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(false));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("system-recover");
        request.SetupGet(x => x.MaxRequests).Returns(2);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(
            logger.Object,
            cacheService.Object,
            clientIpAccessor.Object,
            distributedLock.Object);

        var action = async () => await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("TOO_MANY_REQUESTS");
        cacheService.Verify(
            x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task Should_ReportProtectionSignal_When_RateLimitExceeded()
    {
        var logger = new Mock<ILogger<RateLimitBehavior<IRateLimitedRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        var signalSink = new Mock<ISystemProtectionSignalSink>();
        cacheService
            .Setup(x => x.GetAsync<RateLimitState>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RateLimitState(1, DateTime.UtcNow));
        signalSink
            .Setup(x => x.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, global::Insight.Models.Enums.SystemProtectionMode.ReadOnlyDegraded, "rate-limit", 1, 3));
        var request = new Mock<IRateLimitedRequest>();
        request.SetupGet(x => x.RateLimitKey).Returns("u1");
        request.SetupGet(x => x.MaxRequests).Returns(1);
        request.SetupGet(x => x.WindowSeconds).Returns(60);
        var behavior = new RateLimitBehavior<IRateLimitedRequest, string>(logger.Object, cacheService.Object, Mock.Of<IClientIpAccessor>(), timeProvider: null, systemProtectionSignalSink: signalSink.Object);

        var action = async () => await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
        signalSink.Verify(
            x => x.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "rate-limit" && signal.Name == "rate_limit_exceeded"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}


