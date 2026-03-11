using FluentAssertions;
using Insight.Shared.Results.Models;
using NUnit.Framework;

namespace Insight.Tests.Results;

/// <summary>
/// Result 泛型结果测试，验证成功失败与隐式转换逻辑。
/// </summary>
public class ResultTests
{
    /// <summary>
    /// 测试成功结果应返回指定值并标记为成功。
    /// </summary>
    [Test]
    public void Success_ShouldReturnValueAndSuccess()
    {
        var result = Result<int>.Success(5);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(5);
        result.ErrorMessage.Should().BeNull();
        result.ErrorCode.Should().BeNull();
    }

    /// <summary>
    /// 测试失败结果应包含错误信息且值为默认。
    /// </summary>
    [Test]
    public void Fail_ShouldReturnErrorAndDefaultValue()
    {
        var result = Result<string>.Fail("失败", "E002");

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().BeNull();
        result.ErrorMessage.Should().Be("失败");
        result.ErrorCode.Should().Be("E002");
    }

    /// <summary>
    /// 测试隐式转换应返回结果中的值。
    /// </summary>
    [Test]
    public void ImplicitConversion_ShouldReturnValue()
    {
        var result = Result<string>.Success("ok");
        string? value = result;

        value.Should().Be("ok");
    }
}
