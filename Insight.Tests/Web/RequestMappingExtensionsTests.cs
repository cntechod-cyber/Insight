using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Web.Core.Extensions;
using Insight.Web.Modules.UserProfileManagement.Requests;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RequestMappingExtensionsTests
{
    [Test]
    public void Should_MapRecoverSystemCommand_When_RecoverRequestConverted()
    {
        RecoverSystemRequest request = new()
        {
            AdminKey = "admin-key",
            RecoveryToken = "recover-token",
            IdempotencyKey = "idp-002"
        };

        var command = request.ToCommand();

        command.AdminKey.Should().Be("admin-key");
        command.RecoveryToken.Should().Be("recover-token");
        command.IdempotencyKey.Should().Be("idp-002");
    }

    [Test]
    public void Should_MapGetFeatureFlagQuery_When_FlagNameConverted()
    {
        string flagName = "GeneralFeature";

        var query = flagName.ToGetFeatureFlagQuery();

        query.FlagName.Should().Be("GeneralFeature");
    }

    [Test]
    public void Should_MapCreateUserCommand_When_CreateUserRequestConverted()
    {
        CreateUserRequest request = new()
        {
            UserId = "u-001",
            DisplayName = "测试用户",
            Email = "u001@test.local",
            Roles = new[] { "admin", "operator" }
        };

        var command = request.ToCommand();

        command.UserId.Should().Be("u-001");
        command.DisplayName.Should().Be("测试用户");
        command.Email.Should().Be("u001@test.local");
        command.Roles.Should().BeEquivalentTo("admin", "operator");
    }

    [Test]
    public void Should_MapUserProfileFieldDefinitionCommand_When_RequestConverted()
    {
        UpsertUserProfileFieldDefinitionRequest request = new()
        {
            FieldCode = "wechat_id",
            DisplayName = "微信号",
            ValueType = "Text",
            IsSensitive = true,
            IsRequired = true,
            MaxLength = 32,
            RegexPattern = "^[a-zA-Z0-9_-]+$",
            OptionItems = new[] { "wx-a", "wx-b" },
            GroupName = "Contact",
            SortOrder = 2,
            Description = "用户微信号"
        };

        var command = request.ToCommand();

        command.FieldCode.Should().Be("wechat_id");
        command.DisplayName.Should().Be("微信号");
        command.ValueType.Should().Be("Text");
        command.IsSensitive.Should().BeTrue();
        command.IsRequired.Should().BeTrue();
        command.MaxLength.Should().Be(32);
        command.RegexPattern.Should().Be("^[a-zA-Z0-9_-]+$");
        command.OptionItems.Should().BeEquivalentTo("wx-a", "wx-b");
        command.GroupName.Should().Be("Contact");
        command.SortOrder.Should().Be(2);
        command.Description.Should().Be("用户微信号");
    }

    [Test]
    public void Should_MapUserProfileFieldAliasCommand_When_RequestConverted()
    {
        UpsertUserProfileFieldAliasRequest request = new()
        {
            ConsumerModuleName = "CRM",
            AliasCode = "customer_mobile",
            FieldCode = "mobile_phone",
            IsEnabled = true
        };

        var command = request.ToCommand();

        command.ConsumerModuleName.Should().Be("CRM");
        command.AliasCode.Should().Be("customer_mobile");
        command.FieldCode.Should().Be("mobile_phone");
        command.IsEnabled.Should().BeTrue();
    }

    [Test]
    public void Should_MapUserProfileQuery_When_QueryParametersConverted()
    {
        var query = "CRM".ToGetUserProfileQuery("u-200", "wechat_id,mobile_phone");

        query.UserId.Should().Be("u-200");
        query.ConsumerModuleName.Should().Be("CRM");
        query.FieldCodes.Should().BeEquivalentTo("wechat_id", "mobile_phone");
    }

    [Test]
    public void Should_MapUserProfileFieldCatalogQuery_When_QueryParametersConverted()
    {
        var query = "CRM".ToGetUserProfileFieldCatalogQuery(true);

        query.ConsumerModuleName.Should().Be("CRM");
        query.WritableOnly.Should().BeTrue();
    }

    [Test]
    public void Should_MapDeleteUserProfileValueCommand_When_RequestConverted()
    {
        DeleteUserProfileValueRequest request = new()
        {
            ConsumerModuleName = "CRM"
        };

        var command = request.ToCommand("u-300", "customer_mobile");

        command.UserId.Should().Be("u-300");
        command.ConsumerModuleName.Should().Be("CRM");
        command.FieldCode.Should().Be("customer_mobile");
    }

    [Test]
    public void Should_MapUserProfileReferenceCommand_When_RequestConverted()
    {
        UpsertUserProfileValueReferenceRequest request = new()
        {
            ConsumerModuleName = "CRM",
            UserId = "u-400",
            FieldCode = "customer_mobile",
            BusinessType = "Customer",
            BusinessId = "C-100"
        };

        var command = request.ToCommand();

        command.ConsumerModuleName.Should().Be("CRM");
        command.UserId.Should().Be("u-400");
        command.FieldCode.Should().Be("customer_mobile");
        command.BusinessType.Should().Be("Customer");
        command.BusinessId.Should().Be("C-100");
    }

    [Test]
    public void Should_MapGetUserByUserIdQuery_When_UserIdConverted()
    {
        string userId = "u-lookup";

        var query = userId.ToGetUserByUserIdQuery();

        query.UserId.Should().Be("u-lookup");
    }

    [Test]
    public void Should_MapGetUserListQuery_When_ActiveOnlyConverted()
    {
        var query = true.ToGetUserListQuery();

        query.ActiveOnly.Should().BeTrue();
    }

    [Test]
    public void Should_MapGrantRolePermissionCommand_When_GrantRequestConverted()
    {
        GrantRolePermissionRequest request = new()
        {
            RoleName = "operator",
            PermissionName = "users.read"
        };

        var command = request.ToCommand();

        command.RoleName.Should().Be("operator");
        command.PermissionName.Should().Be("users.read");
    }

    [Test]
    public void Should_MapBatchGrantRolePermissionsCommand_When_BatchRequestConverted()
    {
        BatchGrantRolePermissionsRequest request = new()
        {
            PermissionNames = new[] { "users.read", "roles.read" },
            ResourceKeys = new[] { "module:UserManagement" }
        };

        var command = request.ToCommand("admin");

        command.RoleName.Should().Be("admin");
        command.PermissionNames.Should().BeEquivalentTo("users.read", "roles.read");
        command.ResourceKeys.Should().BeEquivalentTo("module:UserManagement");
        command.Mode.Should().Be(PermissionGrantMode.Replace);
        command.InverseSelection.Should().BeFalse();
    }

    [Test]
    public void Should_MapBatchGrantRolePermissionsCommandMode_When_ModeProvided()
    {
        BatchGrantRolePermissionsRequest request = new()
        {
            Mode = "add"
        };

        var command = request.ToCommand("admin");

        command.Mode.Should().Be(PermissionGrantMode.Add);
    }

    [Test]
    public void Should_MapBatchGrantRolePermissionsCommandMode_When_ModeInvalid()
    {
        BatchGrantRolePermissionsRequest request = new()
        {
            Mode = "unknown-mode"
        };

        var command = request.ToCommand("admin");

        Enum.IsDefined(command.Mode).Should().BeFalse();
    }

    [Test]
    public void Should_MapBatchGrantRolePermissionsCommandInverse_When_InverseProvided()
    {
        BatchGrantRolePermissionsRequest request = new()
        {
            InverseSelection = true
        };

        var command = request.ToCommand("admin");

        command.InverseSelection.Should().BeTrue();
    }

    [Test]
    public void Should_MapGetRolePermissionsQuery_When_RoleNameConverted()
    {
        var query = "admin".ToGetRolePermissionsQuery();

        query.RoleName.Should().Be("admin");
    }

    [Test]
    public void Should_MapGetRolePermissionTreeQuery_When_RoleNameConverted()
    {
        var query = "admin".ToGetRolePermissionTreeQuery();

        query.RoleName.Should().Be("admin");
    }

    [Test]
    public void Should_MapUpdateUserCommand_When_UpdateUserRequestConverted()
    {
        UpdateUserRequest request = new()
        {
            DisplayName = "更新用户",
            Email = "updated@test.local",
            Roles = new[] { "admin" }
        };

        var command = request.ToCommand("u-001");

        command.UserId.Should().Be("u-001");
        command.DisplayName.Should().Be("更新用户");
        command.Email.Should().Be("updated@test.local");
        command.Roles.Should().BeEquivalentTo("admin");
    }

    [Test]
    public void Should_MapUnassignUserRoleCommand_When_RequestConverted()
    {
        UnassignUserRoleRequest request = new()
        {
            RoleName = "operator"
        };

        var command = request.ToCommand("u-009");

        command.UserId.Should().Be("u-009");
        command.RoleName.Should().Be("operator");
    }

    [Test]
    public void Should_MapUpsertPermissionResourceCommand_When_RequestConverted()
    {
        UpsertPermissionResourceRequest request = new()
        {
            ResourceKey = "button:users.export",
            Name = "users.export",
            DisplayName = "导出",
            ResourceType = Insight.Application.Modules.PermissionManagement.Enums.PermissionResourceType.Button,
            Module = "UserManagement",
            PermissionName = "users.export",
            ParentResourceKey = "menu:users"
        };

        var command = request.ToCommand();

        command.ResourceKey.Should().Be("button:users.export");
        command.Name.Should().Be("users.export");
        command.DisplayName.Should().Be("导出");
        command.ResourceType.Should().Be(Insight.Application.Modules.PermissionManagement.Enums.PermissionResourceType.Button);
        command.Module.Should().Be("UserManagement");
        command.PermissionName.Should().Be("users.export");
        command.ParentResourceKey.Should().Be("menu:users");
    }

    [Test]
    public void Should_MapRevokeRolePermissionCommand_When_RevokeRequestConverted()
    {
        RevokeRolePermissionRequest request = new()
        {
            RoleName = "operator",
            PermissionName = "users.read"
        };

        var command = request.ToCommand();

        command.RoleName.Should().Be("operator");
        command.PermissionName.Should().Be("users.read");
    }

    [Test]
    public void Should_MapRefreshUserPermissionsCommand_When_RefreshRequestConverted()
    {
        RefreshUserPermissionsRequest request = new()
        {
            UserId = "u-100"
        };

        var command = request.ToCommand();

        command.UserId.Should().Be("u-100");
    }

    [Test]
    public void Should_MapGetRoleListQuery_When_ActiveOnlyConverted()
    {
        var query = true.ToGetRoleListQuery();

        query.ActiveOnly.Should().BeTrue();
    }

    [Test]
    public void Should_MapGetRoleListQuery_When_AdvancedFiltersProvided()
    {
        DateTime createdFrom = new(2026, 3, 1);
        DateTime createdTo = new(2026, 3, 9);
        var query = true.ToGetRoleListQuery("admin", "Active", "Department", createdFrom, createdTo, 2, 15, "core");

        query.ActiveOnly.Should().BeTrue();
        query.Name.Should().Be("admin");
        query.Status.Should().Be("Active");
        query.DataScope.Should().Be("Department");
        query.CreatedFrom.Should().Be(createdFrom);
        query.CreatedTo.Should().Be(createdTo);
        query.Page.Should().Be(2);
        query.PageSize.Should().Be(15);
        query.Keyword.Should().Be("core");
    }

    [Test]
    public void Should_MapGetUserEffectivePermissionsQuery_When_UserIdConverted()
    {
        var query = "u-effective".ToGetUserEffectivePermissionsQuery();

        query.UserId.Should().Be("u-effective");
    }

    [Test]
    public void Should_MapGetRoleUsersQuery_When_RoleNameAndPagingConverted()
    {
        var query = "operator".ToGetRoleUsersQuery(3, 25);

        query.RoleName.Should().Be("operator");
        query.Page.Should().Be(3);
        query.PageSize.Should().Be(25);
    }

    [Test]
    public void Should_MapCreateRoleCommand_When_CreateRoleRequestConverted()
    {
        CreateRoleRequest request = new()
        {
            RoleName = "auditor",
            Description = "审核角色",
            DataScope = "All"
        };

        var command = request.ToCommand();

        command.RoleName.Should().Be("auditor");
        command.Description.Should().Be("审核角色");
        command.DataScope.Should().Be("All");
    }

    [Test]
    public void Should_MapUpdateRoleCommand_When_UpdateRoleRequestConverted()
    {
        UpdateRoleRequest request = new()
        {
            NewRoleName = "auditor-new",
            Description = "更新描述",
            DataScope = "Self"
        };

        var command = request.ToCommand("auditor");

        command.RoleName.Should().Be("auditor");
        command.NewRoleName.Should().Be("auditor-new");
        command.Description.Should().Be("更新描述");
        command.DataScope.Should().Be("Self");
    }

    [Test]
    public void Should_MapCopyRoleCommand_When_CopyRoleRequestConverted()
    {
        CopyRoleRequest request = new()
        {
            NewRoleName = "auditor-copy",
            Description = "复制角色"
        };

        var command = request.ToCommand("auditor");

        command.SourceRoleName.Should().Be("auditor");
        command.NewRoleName.Should().Be("auditor-copy");
        command.Description.Should().Be("复制角色");
    }
}



