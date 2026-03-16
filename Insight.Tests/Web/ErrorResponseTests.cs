// @file error-response-tests.cs
// @description 错误响应模型单元测试。

using FluentAssertions;
using Insight.Web.Modules.Auth.Requests;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 错误响应模型测试。
/// </summary>
[TestFixture]
public class ErrorResponseTests
{
    /// <summary>
    /// 测试错误响应构造函数赋值。
    /// </summary>
    [Test]
    public void Should_SetProperties_When_Constructed()
    {
        var response = new ErrorResponse("error", "details", "code");

        response.Error.Should().Be("error");
        response.Details.Should().Be("details");
        response.Code.Should().Be("code");
    }

    /// <summary>
    /// 测试默认错误响应实例。
    /// </summary>
    [Test]
    public void Should_CreateDefaultResponse_When_UsingDefaultProperty()
    {
        var response = ErrorResponse.Default;

        response.Error.Should().Be("An unexpected error occurred.");
        response.Details.Should().BeNull();
        response.Code.Should().BeNull();
    }
}


