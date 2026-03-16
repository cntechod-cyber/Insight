// @file validation-exception-tests.cs
// @description 验证异常单元测试。

using FluentAssertions;
using Insight.Application.Core.Exceptions;
using NUnit.Framework;

namespace Insight.Tests.Exceptions;

/// <summary>
/// 验证异常测试。
/// </summary>
[TestFixture]
public class ValidationExceptionTests
{
    /// <summary>
    /// 测试验证异常包含错误列表。
    /// </summary>
    [Test]
    public void Should_SetErrors_When_Created()
    {
        var errors = new[] { "error1", "error2" };
        var exception = new ValidationException("invalid", errors);

        exception.ErrorCode.Should().Be("VALIDATION_ERROR");
        exception.Errors.Should().BeEquivalentTo(errors);
    }
}


