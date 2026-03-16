// @file data-validation-behavior-tests.cs
// @description 数据验证行为单元测试。

using FluentAssertions;
using Insight.Application.Core.Behaviors;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Validation.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 数据验证行为测试。
/// </summary>
[TestFixture]
public class DataValidationBehaviorTests
{
    /// <summary>
    /// 测试数据验证行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<DataValidationBehavior<TestRequest, string>>>();
        var behavior = new DataValidationBehavior<TestRequest, string>(logger.Object);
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

    [Test]
    public async Task Should_ThrowValidationException_When_ValidatorFails()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<TestRequest>, FailedTestRequestValidator>();
        var provider = services.BuildServiceProvider();
        var logger = new Mock<ILogger<DataValidationBehavior<TestRequest, string>>>();
        var behavior = new DataValidationBehavior<TestRequest, string>(logger.Object, provider);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var action = async () => await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Core.Exceptions.ValidationException>();
        exception.Which.Errors.Should().Contain("name invalid");
        called.Should().BeFalse();
    }
}


