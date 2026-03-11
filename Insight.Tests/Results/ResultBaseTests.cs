using FluentAssertions;
using Insight.Shared.Results.Abstracts;
using Insight.Shared.Results.Models;
using NUnit.Framework;

namespace Insight.Tests.Results;

/// <summary>
/// ResultBase 基类结果测试，验证成功与失败结果创建逻辑。
/// </summary>
public class ResultBaseTests
{
    /// <summary>
    /// 测试创建成功结果应返回 SuccessResult 并保持成功状态。
    /// </summary>
    [Test]
    public void Success_ShouldReturnSuccessResult()
    {
        ResultBase result = ResultBase.Success();

        result.Should().BeOfType<SuccessResult>();
        result.IsSuccess.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
        result.ErrorCode.Should().BeNull();
    }

    /// <summary>
    /// 测试创建失败结果应返回 FailureResult 并包含错误信息。
    /// </summary>
    [Test]
    public void Fail_ShouldReturnFailureResult()
    {
        ResultBase result = ResultBase.Fail("错误", "E001");

        result.Should().BeOfType<FailureResult>();
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("错误");
        result.ErrorCode.Should().Be("E001");
    }
}
