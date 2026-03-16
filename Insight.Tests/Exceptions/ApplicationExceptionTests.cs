// @file application-exception-tests.cs
// @description 应用异常相关单元测试。

using FluentAssertions;
using NUnit.Framework;
using ApplicationException = Insight.Application.Core.Exceptions.ApplicationException;

namespace Insight.Tests.Exceptions;

/// <summary>
/// 应用异常测试。
/// </summary>
[TestFixture]
public class ApplicationExceptionTests
{
    /// <summary>
    /// 测试应用异常默认错误码。
    /// </summary>
    [Test]
    public void Should_SetDefaultErrorCode_When_UsingDefaultConstructor()
    {
        var exception = new ApplicationException("message");

        exception.ErrorCode.Should().Be("APPLICATION_ERROR");
        exception.Message.Should().Be("message");
    }

    /// <summary>
    /// 测试应用异常自定义错误码。
    /// </summary>
    [Test]
    public void Should_SetCustomErrorCode_When_Provided()
    {
        var exception = new ApplicationException("message", "CODE");

        exception.ErrorCode.Should().Be("CODE");
    }

    [Test]
    public void Should_SetInnerException_When_UsingThreeArgsConstructor()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new ApplicationException("message", "CODE", inner);

        exception.ErrorCode.Should().Be("CODE");
        exception.InnerException.Should().Be(inner);
    }
}


