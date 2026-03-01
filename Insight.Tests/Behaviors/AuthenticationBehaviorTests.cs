// @file authentication-behavior-tests.cs
// @description 认证行为单元测试。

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
}
