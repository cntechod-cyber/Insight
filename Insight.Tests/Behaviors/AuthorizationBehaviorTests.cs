// @file authorization-behavior-tests.cs
// @description 授权行为单元测试。

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 授权行为测试。
/// </summary>
[TestFixture]
public class AuthorizationBehaviorTests
{
    /// <summary>
    /// 测试授权行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<TestRequest, string>>>();
        var behavior = new AuthorizationBehavior<TestRequest, string>(logger.Object);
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
    /// 测试缺少所需角色时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_UserHasNoRequiredRole()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<IAuthorizedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.Roles).Returns(new[] { "user" });
        var behavior = new AuthorizationBehavior<IAuthorizedRequest, string>(logger.Object, contextAccessor.Object);
        var request = new Mock<IAuthorizedRequest>();
        request.SetupGet(x => x.RequiredRoles).Returns(new[] { "admin" });

        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
    }

    [Test]
    public async Task Should_InvokeNext_When_UserHasRequiredRole()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<IAuthorizedRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.Roles).Returns(new[] { "Admin" });
        var behavior = new AuthorizationBehavior<IAuthorizedRequest, string>(logger.Object, contextAccessor.Object);
        var request = new Mock<IAuthorizedRequest>();
        request.SetupGet(x => x.RequiredRoles).Returns(new[] { "admin" });
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(request.Object, next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Test]
    public async Task Should_ThrowException_When_ContextAccessorMissingWithRequiredRoles()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<IAuthorizedRequest, string>>>();
        var behavior = new AuthorizationBehavior<IAuthorizedRequest, string>(logger.Object);
        var request = new Mock<IAuthorizedRequest>();
        request.SetupGet(x => x.RequiredRoles).Returns(new[] { "admin" });
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
    }
}
