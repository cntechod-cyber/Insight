// @file authentication-behavior-tests.cs
// @description 认证行为单元测试。

using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 认证行为测试。
/// </summary>
[TestFixture]
public class AuthenticationBehaviorTests
{
    /// <summary>
    /// 测试认证行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<TestRequest, string>>>();
        var behavior = new AuthenticationBehavior<TestRequest, string>(logger.Object);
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
    /// 测试需要认证且无用户身份时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_RequestRequiresAuthenticationAndUserMissing()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<IAuthenticatedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.IsAuthenticated).Returns(true);
        contextAccessor.SetupGet(x => x.UserId).Returns((string?)null);
        contextAccessor.SetupGet(x => x.SessionPermissionVersion).Returns((string?)null);
        var behavior = new AuthenticationBehavior<IAuthenticatedRequest, string>(logger.Object, contextAccessor.Object);
        var request = new Mock<IAuthenticatedRequest>();
        request.SetupGet(x => x.RequireAuthentication).Returns(true);

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_RequestRequiresAuthenticationButIdentityNotAuthenticated()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<IAuthenticatedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.IsAuthenticated).Returns(false);
        contextAccessor.SetupGet(x => x.UserId).Returns("user-1");
        contextAccessor.SetupGet(x => x.SessionPermissionVersion).Returns((string?)null);
        var behavior = new AuthenticationBehavior<IAuthenticatedRequest, string>(logger.Object, contextAccessor.Object);
        var request = new Mock<IAuthenticatedRequest>();
        request.SetupGet(x => x.RequireAuthentication).Returns(true);

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_SessionPermissionVersionStale()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<IAuthenticatedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.IsAuthenticated).Returns(true);
        contextAccessor.SetupGet(x => x.UserId).Returns("user-1");
        contextAccessor.SetupGet(x => x.SessionPermissionVersion).Returns("v-old");
        var store = new Mock<IUserPermissionSessionVersionStore>();
        store.Setup(x => x.GetOrCreateAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync("v-new");
        var behavior = new AuthenticationBehavior<IAuthenticatedRequest, string>(
            logger.Object,
            contextAccessor.Object,
            store.Object);
        var request = new Mock<IAuthenticatedRequest>();
        request.SetupGet(x => x.RequireAuthentication).Returns(true);

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_ThrowException_When_SessionPermissionVersionMissing()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<IAuthenticatedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.IsAuthenticated).Returns(true);
        contextAccessor.SetupGet(x => x.UserId).Returns("user-1");
        contextAccessor.SetupGet(x => x.SessionPermissionVersion).Returns((string?)null);
        var store = new Mock<IUserPermissionSessionVersionStore>();
        store.Setup(x => x.GetOrCreateAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync("v-new");
        var behavior = new AuthenticationBehavior<IAuthenticatedRequest, string>(
            logger.Object,
            contextAccessor.Object,
            store.Object);
        var request = new Mock<IAuthenticatedRequest>();
        request.SetupGet(x => x.RequireAuthentication).Returns(true);

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_InvokeNext_When_SessionPermissionVersionMatched()
    {
        var logger = new Mock<ILogger<AuthenticationBehavior<IAuthenticatedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.IsAuthenticated).Returns(true);
        contextAccessor.SetupGet(x => x.UserId).Returns("user-1");
        contextAccessor.SetupGet(x => x.SessionPermissionVersion).Returns("v-1");
        var store = new Mock<IUserPermissionSessionVersionStore>();
        store.Setup(x => x.GetOrCreateAsync("user-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync("v-1");
        var behavior = new AuthenticationBehavior<IAuthenticatedRequest, string>(
            logger.Object,
            contextAccessor.Object,
            store.Object);
        var request = new Mock<IAuthenticatedRequest>();
        request.SetupGet(x => x.RequireAuthentication).Returns(true);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }
}


