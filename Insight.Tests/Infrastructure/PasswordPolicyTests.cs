using System;
using FluentAssertions;
using NUnit.Framework;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class PasswordPolicyTests
{
    [Test]
    public void Should_ReturnFalse_When_PasswordEmpty()
    {
        var options = new AuthSecurityOptions
        {
            MinimumPasswordLength = 8,
            RequireLetter = true,
            RequireDigit = true
        };

        bool result = PasswordPolicy.IsValid(string.Empty, options);

        result.Should().BeFalse();
    }

    [Test]
    public void Should_ReturnFalse_When_LengthTooShort()
    {
        var options = new AuthSecurityOptions
        {
            MinimumPasswordLength = 6,
            RequireLetter = false,
            RequireDigit = false
        };

        bool result = PasswordPolicy.IsValid("12345", options);

        result.Should().BeFalse();
    }

    [Test]
    public void Should_ReturnFalse_When_MissingLetter()
    {
        var options = new AuthSecurityOptions
        {
            MinimumPasswordLength = 4,
            RequireLetter = true,
            RequireDigit = false
        };

        bool result = PasswordPolicy.IsValid("1234", options);

        result.Should().BeFalse();
    }

    [Test]
    public void Should_ReturnFalse_When_MissingDigit()
    {
        var options = new AuthSecurityOptions
        {
            MinimumPasswordLength = 4,
            RequireLetter = false,
            RequireDigit = true
        };

        bool result = PasswordPolicy.IsValid("abcd", options);

        result.Should().BeFalse();
    }

    [Test]
    public void Should_ReturnTrue_When_PasswordValid()
    {
        var options = new AuthSecurityOptions
        {
            MinimumPasswordLength = 6,
            RequireLetter = true,
            RequireDigit = true
        };

        bool result = PasswordPolicy.IsValid("ab12cd", options);

        result.Should().BeTrue();
    }
}


