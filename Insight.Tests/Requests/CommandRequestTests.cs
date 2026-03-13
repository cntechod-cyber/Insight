using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Interfaces;
using NUnit.Framework;

namespace Insight.Tests.Requests;

[TestFixture]
public class CommandRequestTests
{
    [Test]
    public void Should_ExposeActivateLicenseCommandProperties()
    {
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-1",
            IdempotencyKey = "IDP-1",
            CertificatePayload = "{\"licenseKey\":\"LIC-1\"}",
            CertificateSignature = "U0lHTg=="
        };

        command.LicenseKey.Should().Be("LIC-1");
        command.IdempotencyKey.Should().Be("IDP-1");
        command.CertificatePayload.Should().Be("{\"licenseKey\":\"LIC-1\"}");
        command.CertificateSignature.Should().Be("U0lHTg==");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().Contain(new[] { "admin", "operator" });
        command.RateLimitKey.Should().Be("license-activate");
        command.MaxRequests.Should().Be(20);
        command.WindowSeconds.Should().Be(60);
        command.ExpirationSeconds.Should().Be(300);
        command.RequireHardwareValidation.Should().BeTrue();
    }

    [Test]
    public void Should_ExposeRecoverSystemCommandProperties()
    {
        var command = new RecoverSystemCommand
        {
            AdminKey = "ADMIN",
            RecoveryToken = "TOKEN",
            IdempotencyKey = "IDP"
        };

        command.AdminKey.Should().Be("ADMIN");
        command.RecoveryToken.Should().Be("TOKEN");
        command.IdempotencyKey.Should().Be("IDP");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().ContainSingle(item => item == "admin");
        command.RateLimitKey.Should().Be("system-recover");
        command.MaxRequests.Should().Be(10);
        command.WindowSeconds.Should().Be(60);
        command.ExpirationSeconds.Should().Be(300);
        command.RequireHardwareValidation.Should().BeTrue();
    }

    [Test]
    public void Should_ExposeGrantRolePermissionCommandProperties()
    {
        var command = new GrantRolePermissionCommand
        {
            RoleName = "admin",
            PermissionName = "permissions.grant"
        };

        command.RoleName.Should().Be("admin");
        command.PermissionName.Should().Be("permissions.grant");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().BeEmpty();
        command.RequiredPermissions.Should().ContainSingle(item => item == "permissions.grant");
    }

    [Test]
    public void Should_ExposeChangeLicenseStatusCommandProperties()
    {
        var command = new ChangeLicenseStatusCommand
        {
            LicenseKey = "LIC-200",
            Operation = Insight.Models.Enums.LicenseStatusChangeOperation.Suspend,
            RenewDays = 15,
            Reason = "manual",
            ChangedBy = "admin",
            IdempotencyKey = "idp-license-status-1"
        };

        command.LicenseKey.Should().Be("LIC-200");
        command.RequireAuthentication.Should().BeTrue();
        command.RequireHardwareValidation.Should().BeTrue();
        command.RequiredRoles.Should().Contain(new[] { "Admin", "LicenseManager" });
        command.RateLimitKey.Should().Be("change-license-status:LIC-200");
        command.MaxRequests.Should().Be(20);
        command.WindowSeconds.Should().Be(60);
        command.ExpirationSeconds.Should().Be(300);
        command.IdempotencyKey.Should().Be("idp-license-status-1");
        (command is IRateLimitedRequest).Should().BeTrue();
        (command is IIdempotentRequest).Should().BeTrue();
    }

    [Test]
    public void Should_ExposeBatchGrantRolePermissionsCommandProperties()
    {
        var command = new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "permissions.grant", "users.read" },
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Add,
            InverseSelection = true
        };

        command.RoleName.Should().Be("admin");
        command.PermissionNames.Should().BeEquivalentTo("permissions.grant", "users.read");
        command.ResourceKeys.Should().BeEquivalentTo("module:UserManagement");
        command.Mode.Should().Be(PermissionGrantMode.Add);
        command.InverseSelection.Should().BeTrue();
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().BeEmpty();
        command.RequiredPermissions.Should().ContainSingle(item => item == "permissions.grant");
    }

    [Test]
    public void Should_ExposeRefreshUserPermissionsCommandProperties()
    {
        var command = new RefreshUserPermissionsCommand
        {
            UserId = "u-200"
        };

        command.UserId.Should().Be("u-200");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().BeEmpty();
        command.RequiredPermissions.Should().ContainSingle(item => item == "permissions.refresh");
    }

    [Test]
    public void Should_ExposeCopyRoleCommandProperties()
    {
        var command = new CopyRoleCommand
        {
            SourceRoleName = "admin",
            NewRoleName = "admin-copy",
            Description = "复制角色"
        };

        command.SourceRoleName.Should().Be("admin");
        command.NewRoleName.Should().Be("admin-copy");
        command.Description.Should().Be("复制角色");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().BeEmpty();
        command.RequiredPermissions.Should().ContainSingle(item => item == "roles.copy");
    }

    [Test]
    public void Should_ExposeCreateUserCommandProperties()
    {
        var command = new CreateUserCommand
        {
            UserId = "u1",
            DisplayName = "User",
            Email = "u1@example.com",
            Roles = new[] { "operator" }
        };

        command.UserId.Should().Be("u1");
        command.DisplayName.Should().Be("User");
        command.Email.Should().Be("u1@example.com");
        command.Roles.Should().ContainSingle(item => item == "operator");
        command.RequireAuthentication.Should().BeTrue();
        command.RequiredRoles.Should().BeEmpty();
        command.RequiredPermissions.Should().ContainSingle(item => item == "users.create");
    }
}
