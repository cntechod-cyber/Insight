using FluentAssertions;
using Insight.Application.Validation;
using NUnit.Framework;

namespace Insight.Tests.Validation;

[TestFixture]
public class InputFormatValidatorTests
{
    [TestCase("hw:abc-123_DEF", true)]
    [TestCase("fingerprint invalid", false)]
    [TestCase(" ", false)]
    [TestCase("short", false)]
    public void Should_ValidateHardwareFingerprint(string value, bool expected)
    {
        bool actual = InputFormatValidator.IsValidHardwareFingerprint(value);

        actual.Should().Be(expected);
    }

    [TestCase("recover-token-001", true)]
    [TestCase("recover token 001", false)]
    [TestCase("short", false)]
    [TestCase(" ", false)]
    public void Should_ValidateRecoveryToken(string value, bool expected)
    {
        bool actual = InputFormatValidator.IsValidRecoveryToken(value);

        actual.Should().Be(expected);
    }
}
