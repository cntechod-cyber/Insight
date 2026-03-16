using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

/// <summary>
/// StringExtensions 字符串扩展方法测试，验证各种字符串操作的正确性。
/// </summary>
public class StringExtensionsTests
{
    /// <summary>
    /// 测试判断字符串是否为 null 或空应返回正确结果。
    /// 预期：null 或空字符串返回 true，否则返回 false。
    /// </summary>
    [TestCase(null, true)]
    [TestCase("", true)]
    [TestCase(" ", false)]
    [TestCase("hello", false)]
    public void IsNullOrEmpty_ShouldReturnCorrectResult(string? input, bool expected)
    {
        var result = input.IsNullOrEmpty();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试判断字符串是否为 null、空或仅空白应返回正确结果。
    /// 预期：null、空或仅空白字符返回 true，否则返回 false。
    /// </summary>
    [TestCase(null, true)]
    [TestCase("", true)]
    [TestCase("   ", true)]
    [TestCase("hello", false)]
    public void IsNullOrWhiteSpace_ShouldReturnCorrectResult(string? input, bool expected)
    {
        var result = input.IsNullOrWhiteSpace();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试空字符串转换为 null 应返回正确结果。
    /// 预期：空字符串返回 null，非空返回原字符串。
    /// </summary>
    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("hello", "hello")]
    public void NullIfEmpty_ShouldReturnCorrectResult(string? input, string? expected)
    {
        var result = input.NullIfEmpty();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试空或空白字符串转换为 null 应返回正确结果。
    /// 预期：空或空白字符串返回 null，其他返回原字符串。
    /// </summary>
    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase("hello", "hello")]
    public void NullIfWhiteSpace_ShouldReturnCorrectResult(string? input, string? expected)
    {
        var result = input.NullIfWhiteSpace();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试安全转换为整数应返回正确结果。
    /// 预期：有效数字返回转换后的值，无效返回默认值。
    /// </summary>
    [TestCase("123", 123, 0)]
    [TestCase("456", 456, 0)]
    [TestCase("abc", 99, 99)]
    public void ToIntOrDefault_ShouldReturnCorrectResult(string input, int expected, int defaultValue)
    {
        var result = input.ToIntOrDefault(defaultValue);
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试安全转换为长整数应返回正确结果。
    /// 预期：有效数字返回转换后的值，无效返回默认值。
    /// </summary>
    [TestCase("1234567890123", 1234567890123, 0)]
    [TestCase("abc", 99, 99)]
    public void ToLongOrDefault_ShouldReturnCorrectResult(string input, long expected, long defaultValue)
    {
        var result = input.ToLongOrDefault(defaultValue);
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试安全转换为 Guid 应返回正确结果。
    /// 预期：有效 Guid 返回转换后的值，无效返回 Guid.Empty。
    /// </summary>
    [TestCase("00000000-0000-0000-0000-000000000000", "00000000-0000-0000-0000-000000000000")]
    [TestCase("12345678-1234-1234-1234-123456789012", "12345678-1234-1234-1234-123456789012")]
    [TestCase("invalid", "00000000-0000-0000-0000-000000000000")]
    [TestCase("", "00000000-0000-0000-0000-000000000000")]
    public void ToGuidOrDefault_ShouldReturnCorrectResult(string input, string expectedGuid)
    {
        var result = input.ToGuidOrDefault();
        result.Should().Be(Guid.Parse(expectedGuid));
    }

    /// <summary>
    /// 测试将字符串首字母转换为大写应返回正确结果。
    /// 预期：首字母大写，其他字符不变。
    /// </summary>
    [TestCase("hello", "Hello")]
    [TestCase("HELLO", "HELLO")]
    [TestCase("", "")]
    [TestCase("a", "A")]
    public void Capitalize_ShouldReturnCorrectResult(string input, string expected)
    {
        var result = input.Capitalize();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试将字符串首字母转换为小写应返回正确结果。
    /// 预期：首字母小写，其他字符不变。
    /// </summary>
    [TestCase("Hello", "hello")]
    [TestCase("HELLO", "hELLO")]
    [TestCase("", "")]
    [TestCase("A", "a")]
    public void Uncapitalize_ShouldReturnCorrectResult(string input, string expected)
    {
        var result = input.Uncapitalize();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试截断字符串应返回正确结果。
    /// 预期：超过最大长度时添加省略号，否则保持原样。
    /// </summary>
    [TestCase("Hello World", 5, "He...")]
    [TestCase("Hello", 10, "Hello")]
    [TestCase("Hello", 5, "Hello")]
    public void Truncate_ShouldReturnCorrectResult(string input, int maxLength, string expected)
    {
        var result = input.Truncate(maxLength);
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试格式化字符串应返回正确结果。
    /// 预期：占位符被参数替换。
    /// </summary>
    [Test]
    public void FormatWith_ShouldReturnFormattedString()
    {
        var result = "Hello {0}".FormatWith("World");
        result.Should().Be("Hello World");
    }
}

