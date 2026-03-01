// @file audit-behavior-tests.cs
// @description 审计行为单元测试。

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
/// 审计行为测试。
/// </summary>
[TestFixture]
public class AuditBehaviorTests
{
    /// <summary>
    /// 测试审计行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object);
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
