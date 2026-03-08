using FluentAssertions;
using Insight.Web.Extensions;
using Insight.Web.Models;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RequestMappingExtensionsTests
{
    [Test]
    public void Should_MapActivateLicenseCommand_When_ActivateRequestConverted()
    {
        ActivateLicenseRequest request = new()
        {
            LicenseKey = "LIC-001",
            HardwareFingerprint = "hw-001",
            IdempotencyKey = "idp-001"
        };

        var command = request.ToCommand();

        command.LicenseKey.Should().Be("LIC-001");
        command.HardwareFingerprint.Should().Be("hw-001");
        command.IdempotencyKey.Should().Be("idp-001");
    }

    [Test]
    public void Should_MapRecoverSystemCommand_When_RecoverRequestConverted()
    {
        RecoverSystemRequest request = new()
        {
            AdminKey = "admin-key",
            RecoveryToken = "recover-token",
            IdempotencyKey = "idp-002",
            HardwareFingerprint = "hw-002"
        };

        var command = request.ToCommand();

        command.AdminKey.Should().Be("admin-key");
        command.RecoveryToken.Should().Be("recover-token");
        command.IdempotencyKey.Should().Be("idp-002");
        command.HardwareFingerprint.Should().Be("hw-002");
    }

    [Test]
    public void Should_MapGetLicenseQuery_When_LicenseKeyConverted()
    {
        string licenseKey = "LIC-QUERY-001";

        var query = licenseKey.ToGetLicenseQuery();

        query.LicenseKey.Should().Be("LIC-QUERY-001");
    }

    [Test]
    public void Should_MapGetFeatureFlagQuery_When_FlagNameConverted()
    {
        string flagName = "StrictHardwareGuard";

        var query = flagName.ToGetFeatureFlagQuery();

        query.FlagName.Should().Be("StrictHardwareGuard");
    }
}
