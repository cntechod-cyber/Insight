// @file business-rule-exception-tests.cs
// @description 业务规则异常单元测试。

using FluentAssertions;
using Insight.Application.Core.Exceptions;
using NUnit.Framework;

namespace Insight.Tests.Exceptions;

/// <summary>
/// 业务规则异常测试。
/// </summary>
[TestFixture]
public class BusinessRuleExceptionTests
{
    /// <summary>
    /// 测试业务规则异常错误码。
    /// </summary>
    [Test]
    public void Should_SetBusinessRuleErrorCode_When_Created()
    {
        var exception = new BusinessRuleException("rule");

        exception.ErrorCode.Should().Be("BUSINESS_RULE_VIOLATION");
        exception.Message.Should().Be("rule");
    }
}


