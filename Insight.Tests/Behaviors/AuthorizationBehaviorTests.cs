// @file authorization-behavior-tests.cs
// @description 授权行为单元测试。

using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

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

    /// <summary>
    /// 测试拥有所需角色时调用下一个处理器。
    /// </summary>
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

    /// <summary>
    /// 测试权限满足时调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_UserHasRequiredPermission()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<IRequiredPermissionRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.Roles).Returns(new[] { "operator" });
        var checker = new Mock<IRolePermissionChecker>();
        checker.Setup(x => x.HasAnyPermissionAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var behavior = new AuthorizationBehavior<IRequiredPermissionRequest, string>(logger.Object, contextAccessor.Object, checker.Object);
        var request = new Mock<IRequiredPermissionRequest>();
        request.SetupGet(x => x.RequiredPermissions).Returns(new[] { "users.read" });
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

    /// <summary>
    /// 测试权限不足时抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_UserHasNoRequiredPermission()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<IRequiredPermissionRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.Roles).Returns(new[] { "operator" });
        var checker = new Mock<IRolePermissionChecker>();
        checker.Setup(x => x.HasAnyPermissionAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var behavior = new AuthorizationBehavior<IRequiredPermissionRequest, string>(logger.Object, contextAccessor.Object, checker.Object);
        var request = new Mock<IRequiredPermissionRequest>();
        request.SetupGet(x => x.RequiredPermissions).Returns(new[] { "users.read" });
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");
        var action = async () => await behavior.Handle(request.Object, next, CancellationToken.None);

        await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
    }

    /// <summary>
    /// 测试同一请求同时具备权限与角色策略时仅按权限策略校验。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_RequestHasPermissionPolicyAndRolePolicyNotMatched()
    {
        var logger = new Mock<ILogger<AuthorizationBehavior<CombinedPolicyRequest, string>>>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.Roles).Returns(new[] { "operator" });
        var checker = new Mock<IRolePermissionChecker>();
        checker.Setup(x => x.HasAnyPermissionAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var behavior = new AuthorizationBehavior<CombinedPolicyRequest, string>(logger.Object, contextAccessor.Object, checker.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(new CombinedPolicyRequest(), next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    /// <summary>
    /// 测试缺少请求上下文访问器时抛出异常。
    /// </summary>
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

    public sealed class CombinedPolicyRequest : IAuthorizedRequest, IRequiredPermissionRequest
    {
        public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

        public IReadOnlyCollection<string> RequiredPermissions { get; } = new[] { "users.read" };
    }
}
