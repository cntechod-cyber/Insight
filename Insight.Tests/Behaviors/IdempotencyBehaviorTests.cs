// @file idempotency-behavior-tests.cs
// @description 幂等性行为单元测试。

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
using Insight.Shared.Cache.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 幂等性行为测试。
/// </summary>
[TestFixture]
public class IdempotencyBehaviorTests
{
    /// <summary>
    /// 测试幂等性行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<TestRequest, string>>>();
        var behavior = new IdempotencyBehavior<TestRequest, string>(logger.Object);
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
    /// 测试命中幂等缓存时直接返回缓存结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnCachedResponse_When_IdempotentRequestAlreadyProcessed()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService
            .Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("cached");
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k1");
        request.SetupGet(x => x.ExpirationSeconds).Returns(60);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(request.Object, next, CancellationToken.None);

        called.Should().BeFalse();
        result.Should().Be("cached");
    }

    [Test]
    public async Task Should_ThrowException_When_IdempotencyKeyIsEmpty()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns(string.Empty);
        request.SetupGet(x => x.ExpirationSeconds).Returns(60);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("IDEMPOTENCY_KEY_REQUIRED");
    }

    [Test]
    public async Task Should_ThrowException_When_RequestAlreadyInProgress()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        cacheService.Setup(x => x.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k1");
        request.SetupGet(x => x.ExpirationSeconds).Returns(60);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("IDEMPOTENCY_IN_PROGRESS");
    }

    [Test]
    public async Task Should_WriteResponseCache_When_RequestProcessedSuccessfully()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        cacheService.Setup(x => x.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k1");
        request.SetupGet(x => x.ExpirationSeconds).Returns(120);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("fresh");

        var result = await behavior.Handle(request.Object, next, CancellationToken.None);

        result.Should().Be("fresh");
        cacheService.Verify(x => x.SetAsync(It.Is<string>(k => k.Contains("idempotency:lock")), true, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Once);
        cacheService.Verify(x => x.SetAsync(It.Is<string>(k => k.Contains("idempotency:response")), "fresh", TimeSpan.FromSeconds(120), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_RemoveLock_When_HandlerThrowsException()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        cacheService.Setup(x => x.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k1");
        request.SetupGet(x => x.ExpirationSeconds).Returns(60);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object);
        RequestHandlerDelegate<string> next = () => throw new InvalidOperationException("boom");

        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        cacheService.Verify(x => x.RemoveAsync(It.Is<string>(k => k.Contains("idempotency:lock")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_UseDistributedLock_When_DistributedLockProvided()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(true));
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k2");
        request.SetupGet(x => x.ExpirationSeconds).Returns(120);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object, distributedLock.Object);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("fresh"), CancellationToken.None);

        result.Should().Be("fresh");
        distributedLock.Verify(x => x.AcquireAsync(
            It.Is<string>(k => k.Contains("idempotency:lock")),
            It.IsAny<TimeSpan>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_ThrowException_When_DistributedLockNotAcquired()
    {
        var logger = new Mock<ILogger<IdempotencyBehavior<IIdempotentRequest, string>>>();
        var cacheService = new Mock<ICacheService>();
        cacheService.Setup(x => x.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDistributedLockHandle(false));
        var request = new Mock<IIdempotentRequest>();
        request.SetupGet(x => x.IdempotencyKey).Returns("k3");
        request.SetupGet(x => x.ExpirationSeconds).Returns(120);
        var behavior = new IdempotencyBehavior<IIdempotentRequest, string>(logger.Object, cacheService.Object, distributedLock.Object);

        var action = async () => await behavior.Handle(request.Object, () => Task.FromResult("fresh"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("IDEMPOTENCY_IN_PROGRESS");
    }

    private sealed class TestDistributedLockHandle : IDistributedLockHandle
    {
        public TestDistributedLockHandle(bool isAcquired)
        {
            IsAcquired = isAcquired;
        }

        public bool IsAcquired { get; }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
