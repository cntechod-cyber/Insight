using FluentAssertions;
using Insight.Web.Core.Observability;
using Insight.Web.Core.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class StartupSecurityConfigurationValidatorTests
{
    [Test]
    public void Should_NotThrow_When_DevelopmentAndApiKeyMissing()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: true);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = string.Empty
        };
        StartupSecurityOptions startupSecurityOptions = new();
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().NotThrow();
        VerifyWarningLogged(logger, "api key is missing");
    }

    [Test]
    public void Should_Throw_When_NonDevelopmentAndApiKeyMissing()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: false);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = string.Empty
        };
        StartupSecurityOptions startupSecurityOptions = new();
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().Throw<InvalidOperationException>().WithMessage("*api key is missing*");
    }

    [Test]
    public void Should_Throw_When_NonDevelopmentAndApiKeyTooShort()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: false);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = "short-key"
        };
        StartupSecurityOptions startupSecurityOptions = new()
        {
            MinimumApiKeyLength = 16
        };
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().Throw<InvalidOperationException>().WithMessage("*length must be at least*");
    }

    [Test]
    public void Should_Throw_When_NonDevelopmentAndApiKeyDisallowed()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: false);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = "changeme"
        };
        StartupSecurityOptions startupSecurityOptions = new()
        {
            MinimumApiKeyLength = 4,
            DisallowedApiKeys = new List<string> { "changeme" }
        };
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().Throw<InvalidOperationException>().WithMessage("*disallowed value*");
    }

    [Test]
    public void Should_NotThrow_When_NonDevelopmentAndApiKeyValid()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: false);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = "prod-secure-api-key-2026"
        };
        StartupSecurityOptions startupSecurityOptions = new()
        {
            MinimumApiKeyLength = 16,
            DisallowedApiKeys = new List<string> { "changeme" }
        };
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().NotThrow();
    }

    [Test]
    public void Should_NotThrow_When_StrictDisabledInNonDevelopment_And_LogWarning()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: false);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = "short"
        };
        StartupSecurityOptions startupSecurityOptions = new()
        {
            EnforceStrictApiKeyInNonDevelopment = false,
            MinimumApiKeyLength = 16
        };
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().NotThrow();
        VerifyWarningLogged(logger, "length must be at least");
    }

    [Test]
    public void Should_NotThrow_When_DevelopmentAndApiKeyDisallowed_And_LogWarning()
    {
        Mock<IHostEnvironment> hostEnvironment = CreateHostEnvironment(isDevelopment: true);
        HeaderAuthenticationOptions headerAuthenticationOptions = new()
        {
            ApiKey = "changeme"
        };
        StartupSecurityOptions startupSecurityOptions = new()
        {
            MinimumApiKeyLength = 4,
            DisallowedApiKeys = new List<string> { "changeme" }
        };
        Mock<ILogger<StartupSecurityConfigurationValidator>> logger = new();
        StartupSecurityConfigurationValidator validator = new(hostEnvironment.Object, Options.Create(headerAuthenticationOptions), startupSecurityOptions, logger.Object);

        Action action = validator.Validate;

        action.Should().NotThrow();
        VerifyWarningLogged(logger, "disallowed value");
    }

    private static Mock<IHostEnvironment> CreateHostEnvironment(bool isDevelopment)
    {
        Mock<IHostEnvironment> hostEnvironment = new();
        hostEnvironment.Setup(x => x.EnvironmentName).Returns(isDevelopment ? Environments.Development : Environments.Production);
        return hostEnvironment;
    }

    private static void VerifyWarningLogged(Mock<ILogger<StartupSecurityConfigurationValidator>> logger, string expectedMessagePart)
    {
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((value, _) => value.ToString()!.Contains(expectedMessagePart, StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}


