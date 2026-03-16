using FluentAssertions;
using Insight.Application.Core.Validation;
using NUnit.Framework;

namespace Insight.Tests.Validation;

[TestFixture]
public class InputFormatValidatorTests
{
    [TestCase("A1B2C3D4E5F60718", true)]
    [TestCase("a1b2c3d4e5f60718", true)]
    [TestCase("0123456789ABCDEF", true)]
    [TestCase("hw:abc-123_DEF", true)]
    [TestCase("fingerprint invalid", false)]
    [TestCase(" ", false)]
    [TestCase("short", false)]
    [TestCase("A1B2C3", false)]
    [TestCase("A1B2C3D4E5F607180", false)]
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


