using FluentAssertions;
using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.PermissionManagement.Services;
using Insight.Infrastructure.Modules.UserProfileManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class UserProfileCommandHandlerTests
{
    [Test]
    public async Task Should_RunMinimalFlow_When_DefinitionGrantAndValueConfigured()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-profile",
            DisplayName = "资料用户",
            Email = "profile@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);

        var definitionHandler = new UpsertUserProfileFieldDefinitionCommandHandler(context, unitOfWork);
        var definitionResult = await ExecuteWithTransactionAsync(
            context,
            () => definitionHandler.HandleAsync(new UpsertUserProfileFieldDefinitionCommand
            {
                FieldCode = "wechat_id",
                DisplayName = "微信号",
                ValueType = "Text",
                IsSensitive = false
            }, CancellationToken.None));

        definitionResult.IsSuccess.Should().BeTrue();

        var grantHandler = new UpsertUserProfileFieldGrantCommandHandler(context, unitOfWork);
        var grantResult = await ExecuteWithTransactionAsync(
            context,
            () => grantHandler.HandleAsync(new UpsertUserProfileFieldGrantCommand
            {
                ConsumerModuleName = "CRM",
                FieldCode = "wechat_id",
                CanRead = true,
                CanWrite = true
            }, CancellationToken.None));

        grantResult.IsSuccess.Should().BeTrue();

        var valueHandler = new SetUserProfileValueCommandHandler(context, unitOfWork);
        var valueResult = await ExecuteWithTransactionAsync(
            context,
            () => valueHandler.HandleAsync(new SetUserProfileValueCommand
            {
                UserId = "u-profile",
                ConsumerModuleName = "CRM",
                FieldCode = "wechat_id",
                Value = "wx-001"
            }, CancellationToken.None));

        valueResult.IsSuccess.Should().BeTrue();
        valueResult.Value!.Value.Should().Be("wx-001");

        var queryHandler = new GetUserProfileQueryHandler(context);
        var queryResult = await queryHandler.HandleAsync(new GetUserProfileQuery
        {
            UserId = "u-profile",
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        queryResult.IsSuccess.Should().BeTrue();
        queryResult.Value.Should().NotBeNull();
        queryResult.Value!.Items.Should().ContainSingle();
        queryResult.Value.Items.Single().RequestedFieldCode.Should().Be("wechat_id");
        queryResult.Value.Items.Single().FieldCode.Should().Be("wechat_id");
        queryResult.Value.Items.Single().Value.Should().Be("wx-001");
        queryResult.Value.Items.Single().CanWrite.Should().BeTrue();
        queryResult.Value.Items.Single().SourceKind.Should().Be("FieldCode");
    }

    [Test]
    public async Task Should_ResolveAlias_When_SettingAndQueryingProfileValue()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-alias",
            DisplayName = "别名用户",
            Email = "alias@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var definitionHandler = new UpsertUserProfileFieldDefinitionCommandHandler(context, unitOfWork);
        var grantHandler = new UpsertUserProfileFieldGrantCommandHandler(context, unitOfWork);
        var aliasHandler = new UpsertUserProfileFieldAliasCommandHandler(context, unitOfWork);
        var valueHandler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        await ExecuteWithTransactionAsync(
            context,
            () => definitionHandler.HandleAsync(new UpsertUserProfileFieldDefinitionCommand
            {
                FieldCode = "mobile_phone",
                DisplayName = "手机号",
                ValueType = "Text"
            }, CancellationToken.None));
        await ExecuteWithTransactionAsync(
            context,
            () => grantHandler.HandleAsync(new UpsertUserProfileFieldGrantCommand
            {
                ConsumerModuleName = "CRM",
                FieldCode = "mobile_phone",
                CanRead = true,
                CanWrite = true
            }, CancellationToken.None));
        await ExecuteWithTransactionAsync(
            context,
            () => aliasHandler.HandleAsync(new UpsertUserProfileFieldAliasCommand
            {
                ConsumerModuleName = "CRM",
                AliasCode = "customer_mobile",
                FieldCode = "mobile_phone"
            }, CancellationToken.None));

        var valueResult = await ExecuteWithTransactionAsync(
            context,
            () => valueHandler.HandleAsync(new SetUserProfileValueCommand
            {
                UserId = "u-alias",
                ConsumerModuleName = "CRM",
                FieldCode = "customer_mobile",
                Value = "13900139000"
            }, CancellationToken.None));

        valueResult.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        UserProfileValue entity = await context.UserProfileValues.SingleAsync(item => item.UserId == "u-alias");
        entity.FieldCode.Should().Be("mobile_phone");

        var queryHandler = new GetUserProfileQueryHandler(context);
        var queryResult = await queryHandler.HandleAsync(new GetUserProfileQuery
        {
            UserId = "u-alias",
            ConsumerModuleName = "CRM",
            FieldCodes = new[] { "customer_mobile" }
        }, CancellationToken.None);

        queryResult.IsSuccess.Should().BeTrue();
        queryResult.Value.Should().NotBeNull();
        queryResult.Value!.Items.Should().ContainSingle();
        queryResult.Value.Items.Single().RequestedFieldCode.Should().Be("customer_mobile");
        queryResult.Value.Items.Single().FieldCode.Should().Be("mobile_phone");
        queryResult.Value.Items.Single().Value.Should().Be("13900139000");
        queryResult.Value.Items.Single().CanWrite.Should().BeTrue();
        queryResult.Value.Items.Single().SourceKind.Should().Be("Alias");
    }

    [Test]
    public async Task Should_MaskSensitiveValue_When_UserLacksSensitivePermission()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-sensitive",
            DisplayName = "敏感用户",
            Email = "sensitive@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "profile-reader",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.All,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "profile-reader",
            PermissionName = "userprofiles.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = UserProfileFieldValueType.Text,
            IsSensitive = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "mobile_phone",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValues.Add(new UserProfileValue
        {
            UserId = "u-sensitive",
            FieldCode = "mobile_phone",
            Value = "13800138000",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("reader-1", new[] { "profile-reader" }, "trace-1", true);
        var permissionChecker = new RolePermissionChecker(context);
        var handler = new GetUserProfileQueryHandler(context, accessor, permissionChecker);

        var result = await handler.HandleAsync(new GetUserProfileQuery
        {
            UserId = "u-sensitive",
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle();
        result.Value.Items.Single().IsMasked.Should().BeTrue();
        result.Value.Items.Single().Value.Should().NotBe("13800138000");
        result.Value.Items.Single().CanWrite.Should().BeTrue();
    }

    [Test]
    public async Task Should_BlockWrite_When_ModuleGrantMissing()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-blocked",
            DisplayName = "受限用户",
            Email = "blocked@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "qq_number",
            DisplayName = "QQ",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new SetUserProfileValueCommand
        {
            UserId = "u-blocked",
            ConsumerModuleName = "CRM",
            FieldCode = "qq_number",
            Value = "123456"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_PROFILE_FIELD_WRITE_FORBIDDEN");
    }

    [Test]
    public async Task Should_RespectDepartmentScope_When_QueryingOtherDepartmentUser()
    {
        await using var context = await CreateContextAsync();
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "dept-reader",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Department,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-current",
                DisplayName = "当前用户",
                Email = "current@test.local",
                Roles = "dept-reader",
                DepartmentId = 10,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserAccount
            {
                UserId = "u-other",
                DisplayName = "其他部门用户",
                Email = "other@test.local",
                Roles = "user",
                DepartmentId = 11,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "wechat_id",
            DisplayName = "微信号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "wechat_id",
            CanRead = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValues.Add(new UserProfileValue
        {
            UserId = "u-other",
            FieldCode = "wechat_id",
            Value = "wx-other",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-current", new[] { "dept-reader" }, "trace-scope", true);
        var handler = new GetUserProfileQueryHandler(context, accessor);

        var result = await handler.HandleAsync(new GetUserProfileQuery
        {
            UserId = "u-other",
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Test]
    public async Task Should_WriteHistory_When_ProfileValueUpdated()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-history",
            DisplayName = "历史用户",
            Email = "history@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "wechat_id",
            DisplayName = "微信号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "wechat_id",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValues.Add(new UserProfileValue
        {
            UserId = "u-history",
            FieldCode = "wechat_id",
            Value = "wx-old",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        var result = await ExecuteWithTransactionAsync(
            context,
            () => handler.HandleAsync(new SetUserProfileValueCommand
            {
                UserId = "u-history",
                ConsumerModuleName = "CRM",
                FieldCode = "wechat_id",
                Value = "wx-new"
            }, CancellationToken.None));

        result.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        UserProfileValueHistory history = await context.UserProfileValueHistories.SingleAsync(item => item.UserId == "u-history");
        history.Value.Should().Be("wx-old");
        history.ChangeReason.Should().Be("Update");
        history.Version.Should().Be(1);
    }

    [Test]
    public async Task Should_SoftDeleteValueAndWriteHistory_When_DeleteRequested()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-delete",
            DisplayName = "删除用户",
            Email = "delete@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "qq_number",
            DisplayName = "QQ",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "qq_number",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValues.Add(new UserProfileValue
        {
            UserId = "u-delete",
            FieldCode = "qq_number",
            Value = "123456",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new DeleteUserProfileValueCommandHandler(context, unitOfWork);

        var result = await ExecuteWithTransactionAsync(
            context,
            () => handler.HandleAsync(new DeleteUserProfileValueCommand
            {
                UserId = "u-delete",
                ConsumerModuleName = "CRM",
                FieldCode = "qq_number"
            }, CancellationToken.None));

        result.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        UserProfileValue value = await context.UserProfileValues.SingleAsync(item => item.UserId == "u-delete");
        value.IsDeleted.Should().BeTrue();
        UserProfileValueHistory history = await context.UserProfileValueHistories.SingleAsync(item => item.UserId == "u-delete");
        history.Value.Should().Be("123456");
        history.ChangeReason.Should().Be("Delete");
        history.Version.Should().Be(1);
    }

    [Test]
    public async Task Should_BlockDelete_When_ProfileValueReferenced()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-ref",
            DisplayName = "引用用户",
            Email = "ref@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "mobile_phone",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValues.Add(new UserProfileValue
        {
            UserId = "u-ref",
            FieldCode = "mobile_phone",
            Value = "13900139000",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileValueReferences.Add(new UserProfileValueReference
        {
            ModuleName = "CRM",
            UserId = "u-ref",
            FieldCode = "mobile_phone",
            BusinessType = "Customer",
            BusinessId = "C-001",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new DeleteUserProfileValueCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new DeleteUserProfileValueCommand
        {
            UserId = "u-ref",
            ConsumerModuleName = "CRM",
            FieldCode = "mobile_phone"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_PROFILE_VALUE_IN_USE");
    }

    [Test]
    public async Task Should_ResolveAlias_When_RegisteringReference()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldAliases.Add(new UserProfileFieldAlias
        {
            ModuleName = "CRM",
            AliasCode = "customer_mobile",
            FieldCode = "mobile_phone",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new UpsertUserProfileValueReferenceCommandHandler(context, unitOfWork);

        var result = await ExecuteWithTransactionAsync(
            context,
            () => handler.HandleAsync(new UpsertUserProfileValueReferenceCommand
            {
                ConsumerModuleName = "CRM",
                UserId = "u-ref-alias",
                FieldCode = "customer_mobile",
                BusinessType = "Customer",
                BusinessId = "C-002"
            }, CancellationToken.None));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.FieldCode.Should().Be("mobile_phone");
        context.ChangeTracker.Clear();
        UserProfileValueReference entity = await context.UserProfileValueReferences.SingleAsync();
        entity.FieldCode.Should().Be("mobile_phone");
    }

    [Test]
    public async Task Should_ReturnFieldCatalog_When_ModuleConfigured()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.AddRange(
            new UserProfileFieldDefinition
            {
                FieldCode = "mobile_phone",
                DisplayName = "手机号",
                ValueType = UserProfileFieldValueType.Text,
                IsSensitive = true,
                IsEnabled = true,
                Description = "手机号字段",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldDefinition
            {
                FieldCode = "wechat_id",
                DisplayName = "微信号",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        context.UserProfileFieldGrants.AddRange(
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "mobile_phone",
                CanRead = true,
                CanWrite = true,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "wechat_id",
                CanRead = true,
                CanWrite = false,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        context.UserProfileFieldAliases.Add(new UserProfileFieldAlias
        {
            ModuleName = "CRM",
            AliasCode = "customer_mobile",
            FieldCode = "mobile_phone",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserProfileFieldCatalogQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().HaveCount(2);
        UserProfileFieldCatalogItem mobile = result.Value.Single(item => item.FieldCode == "mobile_phone");
        mobile.RequestedFieldCode.Should().Be("customer_mobile");
        mobile.SourceKind.Should().Be("Alias");
        mobile.CanWrite.Should().BeTrue();
        mobile.IsSensitive.Should().BeTrue();
        mobile.IsRequired.Should().BeFalse();
        mobile.GroupName.Should().BeNull();
        mobile.SortOrder.Should().Be(0);
        mobile.Description.Should().Be("手机号字段");
        UserProfileFieldCatalogItem wechat = result.Value.Single(item => item.FieldCode == "wechat_id");
        wechat.RequestedFieldCode.Should().Be("wechat_id");
        wechat.SourceKind.Should().Be("FieldCode");
        wechat.CanWrite.Should().BeFalse();
    }

    [Test]
    public async Task Should_FilterWritableFields_When_CatalogRequestedWritableOnly()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.AddRange(
            new UserProfileFieldDefinition
            {
                FieldCode = "mobile_phone",
                DisplayName = "手机号",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldDefinition
            {
                FieldCode = "wechat_id",
                DisplayName = "微信号",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        context.UserProfileFieldGrants.AddRange(
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "mobile_phone",
                CanRead = true,
                CanWrite = true,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "wechat_id",
                CanRead = true,
                CanWrite = false,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new GetUserProfileFieldCatalogQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = "CRM",
            WritableOnly = true
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().ContainSingle();
        result.Value.Single().FieldCode.Should().Be("mobile_phone");
    }

    [Test]
    public async Task Should_ReturnFail_When_ProfileValueExceedsMaxLength()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-max",
            DisplayName = "长度用户",
            Email = "max@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "wechat_id",
            DisplayName = "微信号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            MaxLength = 5,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "wechat_id",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new SetUserProfileValueCommand
        {
            UserId = "u-max",
            ConsumerModuleName = "CRM",
            FieldCode = "wechat_id",
            Value = "abcdef"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_PROFILE_VALUE_TOO_LONG");
    }

    [Test]
    public async Task Should_ReturnFail_When_ProfileValueDoesNotMatchRegex()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-regex",
            DisplayName = "正则用户",
            Email = "regex@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            RegexPattern = "^1\\d{10}$",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "mobile_phone",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new SetUserProfileValueCommand
        {
            UserId = "u-regex",
            ConsumerModuleName = "CRM",
            FieldCode = "mobile_phone",
            Value = "abc"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_PROFILE_VALUE_FORMAT_INVALID");
    }

    [Test]
    public async Task Should_ReturnRuleMetadata_When_FieldCatalogRequested()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            IsRequired = true,
            MaxLength = 11,
            RegexPattern = "^1\\d{10}$",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "mobile_phone",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserProfileFieldCatalogQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().ContainSingle();
        UserProfileFieldCatalogItem item = result.Value.Single();
        item.IsRequired.Should().BeTrue();
        item.MaxLength.Should().Be(11);
        item.RegexPattern.Should().Be("^1\\d{10}$");
    }

    [Test]
    public async Task Should_ReturnFail_When_ProfileValueNotInOptionItems()
    {
        await using var context = await CreateContextAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-option",
            DisplayName = "选项用户",
            Email = "option@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "customer_level",
            DisplayName = "客户等级",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            OptionItemsSerialized = "A\nB\nC",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "customer_level",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new SetUserProfileValueCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new SetUserProfileValueCommand
        {
            UserId = "u-option",
            ConsumerModuleName = "CRM",
            FieldCode = "customer_level",
            Value = "D"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_PROFILE_VALUE_OPTION_INVALID");
    }

    [Test]
    public async Task Should_ReturnOptionItems_When_FieldCatalogRequested()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.Add(new UserProfileFieldDefinition
        {
            FieldCode = "customer_level",
            DisplayName = "客户等级",
            ValueType = UserProfileFieldValueType.Text,
            IsEnabled = true,
            OptionItemsSerialized = "A\nB\nC",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserProfileFieldGrants.Add(new UserProfileFieldGrant
        {
            ModuleName = "CRM",
            FieldCode = "customer_level",
            CanRead = true,
            CanWrite = true,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserProfileFieldCatalogQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().ContainSingle();
        result.Value.Single().OptionItems.Should().BeEquivalentTo("A", "B", "C");
    }

    [Test]
    public async Task Should_ReturnCatalogOrderedByGroupAndSortOrder_When_FieldCatalogRequested()
    {
        await using var context = await CreateContextAsync();
        context.UserProfileFieldDefinitions.AddRange(
            new UserProfileFieldDefinition
            {
                FieldCode = "emergency_contact",
                DisplayName = "紧急联系人",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                GroupName = "Emergency",
                SortOrder = 2,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldDefinition
            {
                FieldCode = "mobile_phone",
                DisplayName = "手机号",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                GroupName = "Contact",
                SortOrder = 2,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldDefinition
            {
                FieldCode = "wechat_id",
                DisplayName = "微信号",
                ValueType = UserProfileFieldValueType.Text,
                IsEnabled = true,
                GroupName = "Contact",
                SortOrder = 1,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        context.UserProfileFieldGrants.AddRange(
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "emergency_contact",
                CanRead = true,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "mobile_phone",
                CanRead = true,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserProfileFieldGrant
            {
                ModuleName = "CRM",
                FieldCode = "wechat_id",
                CanRead = true,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new GetUserProfileFieldCatalogQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Select(item => item.FieldCode).Should().ContainInOrder("wechat_id", "mobile_phone", "emergency_contact");
        result.Value[0].GroupName.Should().Be("Contact");
        result.Value[0].SortOrder.Should().Be(1);
        result.Value[1].GroupName.Should().Be("Contact");
        result.Value[1].SortOrder.Should().Be(2);
        result.Value[2].GroupName.Should().Be("Emergency");
        result.Value[2].SortOrder.Should().Be(2);
    }

    private static async Task<AppDbContext> CreateContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    private static async Task<T> ExecuteWithTransactionAsync<T>(AppDbContext context, Func<Task<T>> action)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        T result = await action();
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }
}
