// @file not-found-exception-tests.cs
// @description 未找到异常单元测试。

using FluentAssertions;
using Insight.Application.Core.Exceptions;
using NUnit.Framework;

namespace Insight.Tests.Exceptions;

/// <summary>
/// 未找到异常测试。
/// </summary>
[TestFixture]
public class NotFoundExceptionTests
{
    /// <summary>
    /// 测试未找到异常消息与错误码。
    /// </summary>
    [Test]
    public void Should_SetMessageAndCode_When_Created()
    {
        var exception = new NotFoundException("Resource", 123);

        exception.ErrorCode.Should().Be("NOT_FOUND");
        exception.Message.Should().Contain("Resource");
        exception.Message.Should().Contain("123");
    }
}


