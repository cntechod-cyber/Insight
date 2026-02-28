using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

public class StringExtensionsTests
{
    [TestCase(null, true)]
    [TestCase("", true)]
    [TestCase(" ", false)]
    [TestCase("hello", false)]
    public void IsNullOrEmpty_ShouldReturnCorrectResult(string? input, bool expected)
    {
        var result = input.IsNullOrEmpty();
        result.Should().Be(expected);
    }

    [TestCase(null, true)]
    [TestCase("", true)]
    [TestCase("   ", true)]
    [TestCase("hello", false)]
    public void IsNullOrWhiteSpace_ShouldReturnCorrectResult(string? input, bool expected)
    {
        var result = input.IsNullOrWhiteSpace();
        result.Should().Be(expected);
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("hello", "hello")]
    public void NullIfEmpty_ShouldReturnCorrectResult(string? input, string? expected)
    {
        var result = input.NullIfEmpty();
        result.Should().Be(expected);
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase("hello", "hello")]
    public void NullIfWhiteSpace_ShouldReturnCorrectResult(string? input, string? expected)
    {
        var result = input.NullIfWhiteSpace();
        result.Should().Be(expected);
    }

    [TestCase("123", 123, 0)]
    [TestCase("456", 456, 0)]
    [TestCase("abc", 99, 99)]
    public void ToIntOrDefault_ShouldReturnCorrectResult(string input, int expected, int defaultValue)
    {
        var result = input.ToIntOrDefault(defaultValue);
        result.Should().Be(expected);
    }

    [TestCase("1234567890123", 1234567890123, 0)]
    [TestCase("abc", 99, 99)]
    public void ToLongOrDefault_ShouldReturnCorrectResult(string input, long expected, long defaultValue)
    {
        var result = input.ToLongOrDefault(defaultValue);
        result.Should().Be(expected);
    }

    [TestCase("00000000-0000-0000-0000-000000000000", "00000000-0000-0000-0000-000000000000")]
    [TestCase("12345678-1234-1234-1234-123456789012", "12345678-1234-1234-1234-123456789012")]
    [TestCase("invalid", "00000000-0000-0000-0000-000000000000")]
    [TestCase("", "00000000-0000-0000-0000-000000000000")]
    public void ToGuidOrDefault_ShouldReturnCorrectResult(string input, string expectedGuid)
    {
        var result = input.ToGuidOrDefault();
        result.Should().Be(Guid.Parse(expectedGuid));
    }

    [TestCase("hello", "Hello")]
    [TestCase("HELLO", "HELLO")]
    [TestCase("", "")]
    [TestCase("a", "A")]
    public void Capitalize_ShouldReturnCorrectResult(string input, string expected)
    {
        var result = input.Capitalize();
        result.Should().Be(expected);
    }

    [TestCase("Hello", "hello")]
    [TestCase("HELLO", "hELLO")]
    [TestCase("", "")]
    [TestCase("A", "a")]
    public void Uncapitalize_ShouldReturnCorrectResult(string input, string expected)
    {
        var result = input.Uncapitalize();
        result.Should().Be(expected);
    }

    [TestCase("Hello World", 5, "He...")]
    [TestCase("Hello", 10, "Hello")]
    [TestCase("Hello", 5, "Hello")]
    public void Truncate_ShouldReturnCorrectResult(string input, int maxLength, string expected)
    {
        var result = input.Truncate(maxLength);
        result.Should().Be(expected);
    }

    [Test]
    public void FormatWith_ShouldReturnFormattedString()
    {
        var result = "Hello {0}".FormatWith("World");
        result.Should().Be("Hello World");
    }
}
