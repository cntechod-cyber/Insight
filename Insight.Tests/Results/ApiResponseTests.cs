using System;
using FluentAssertions;
using Insight.Shared.Results.Models;
using NUnit.Framework;

namespace Insight.Tests.Results;

/// <summary>
/// ApiResponse 响应模型测试，验证成功与失败响应的字段映射。
/// </summary>
public class ApiResponseTests
{
    /// <summary>
    /// 测试成功响应应包含追踪标识并返回数据。
    /// </summary>
    [Test]
    public void Ok_ShouldReturnSuccessResponse()
    {
        var payload = new { Name = "Insight" };

        ApiResponse response = ApiResponse.Ok("trace-1", payload);

        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-1");
        response.Data.Should().Be(payload);
        response.Code.Should().BeNull();
        response.Message.Should().BeEmpty();
        response.Errors.Should().BeNull();
        response.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// 测试失败响应应包含默认错误码与错误信息。
    /// </summary>
    [Test]
    public void Fail_ShouldReturnDefaultErrorCode()
    {
        ApiResponse response = ApiResponse.Fail("trace-2", "失败");

        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-2");
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("INTERNAL_ERROR");
        response.Error.Message.Should().Be("失败");
        response.Code.Should().Be("INTERNAL_ERROR");
        response.Message.Should().Be("失败");
        response.Errors.Should().BeNull();
    }

    /// <summary>
    /// 测试失败响应应保留传入的错误码与错误详情列表。
    /// </summary>
    [Test]
    public void Fail_ShouldReturnProvidedCodeAndDetails()
    {
        var details = new[] { "error-1", "error-2" };

        ApiResponse response = ApiResponse.Fail("trace-3", "失败", "E003", details);

        response.Success.Should().BeFalse();
        response.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be("E003");
        response.Error.Message.Should().Be("失败");
        response.Errors.Should().BeEquivalentTo(details);
    }
}
