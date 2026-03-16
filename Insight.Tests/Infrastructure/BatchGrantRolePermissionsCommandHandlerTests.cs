using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class BatchGrantRolePermissionsCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_RoleNameMissing()
    {
        await using var context = CreateContext("batch-grant-role-missing");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = " ",
            PermissionNames = new[] { "perm.read" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_ModeNotSupported()
    {
        await using var context = CreateContext("batch-grant-mode-not-supported");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.read" },
            Mode = (PermissionGrantMode)0
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("MODE_NOT_SUPPORTED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_PermissionUnknown()
    {
        await using var context = CreateContext("batch-grant-permission-unknown");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.unknown" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFailure_When_ResourceKeyUnknown()
    {
        await using var context = CreateContext("batch-grant-resource-unknown");
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:not-found" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RESOURCE_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFailure_When_ResourceScopeHasNoPermissions()
    {
        await using var context = CreateContext("batch-grant-resource-scope-empty");
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "module:EmptyModule",
            Name = "EmptyModule",
            DisplayName = "EmptyModule",
            ResourceType = 1,
            Module = "EmptyModule",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:EmptyModule" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RESOURCE_SCOPE_EMPTY");
    }

    [Test]
    public async Task Should_ReturnPermissionNotFound_When_InputPermissionUnknownAndScopeEmpty()
    {
        await using var context = CreateContext("batch-grant-scope-empty-with-unknown-permission");
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "module:EmptyModule",
            Name = "EmptyModule",
            DisplayName = "EmptyModule",
            ResourceType = 1,
            Module = "EmptyModule",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:EmptyModule" },
            PermissionNames = new[] { "perm.unknown" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReplacePermissions_When_BatchGranted()
    {
        await using var context = CreateContext("batch-grant-replace");
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:perm.a",
                Name = "perm.a",
                DisplayName = "a",
                ResourceType = 3,
                Module = "module",
                PermissionName = "perm.a",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:perm.b",
                Name = "perm.b",
                DisplayName = "b",
                ResourceType = 3,
                Module = "module",
                PermissionName = "perm.b",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:perm.c",
                Name = "perm.c",
                DisplayName = "c",
                ResourceType = 3,
                Module = "module",
                PermissionName = "perm.c",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.a",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.b",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.b", "perm.c" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.b", "perm.c" }
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("perm.b", "perm.c");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.b");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.c");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "perm.a");
        context.RolePermissionBindings.Where(item => item.PermissionName == "perm.b" || item.PermissionName == "perm.c")
            .Should()
            .OnlyContain(item => item.ResourceId.HasValue);
    }

    [Test]
    public async Task Should_AddPermissions_When_AddModeSpecified()
    {
        await using var context = CreateContext("batch-grant-add-mode");
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:perm.a",
                Name = "perm.a",
                DisplayName = "a",
                ResourceType = 3,
                Module = "module",
                PermissionName = "perm.a",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:perm.b",
                Name = "perm.b",
                DisplayName = "b",
                ResourceType = 3,
                Module = "module",
                PermissionName = "perm.b",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "perm.a",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.a", "perm.b" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.b" },
            Mode = PermissionGrantMode.Add
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("perm.a", "perm.b");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.a");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.b");
    }

    [Test]
    public async Task Should_RemovePermissions_When_RemoveModeSpecified()
    {
        await using var context = CreateContext("batch-grant-remove-mode");
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.a",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "perm.b",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.a", "perm.b" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "perm.a" },
            Mode = PermissionGrantMode.Remove
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("perm.b");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "perm.b");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "perm.a");
    }

    [Test]
    public async Task Should_ClearPermissions_When_EmptyPermissionsProvided()
    {
        await using var context = CreateContext("batch-grant-clear");
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "perm.a",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "perm.a" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = Array.Empty<string>()
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEmpty();
        context.RolePermissionBindings.Should().BeEmpty();
    }

    [Test]
    public async Task Should_GrantByResourceKeys_When_ResourceTreeProvided()
    {
        await using var context = CreateContext("batch-grant-resource-tree");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 2,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" }
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("users.read", "users.update");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.read" && item.ResourceId.HasValue);
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.update" && item.ResourceId.HasValue);
    }

    [Test]
    public async Task Should_ReturnFailure_When_InverseSelectionWithoutScope()
    {
        await using var context = CreateContext("batch-grant-inverse-without-scope");
        var handler = CreateHandler(context, new[] { "users.read" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "users.read" },
            InverseSelection = true
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RESOURCE_SCOPE_REQUIRED");
    }

    [Test]
    public async Task Should_GrantInversePermissions_When_InverseSelectionEnabled()
    {
        await using var context = CreateContext("batch-grant-inverse-enabled");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.delete",
                Name = "users.delete",
                DisplayName = "users.delete",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.delete",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update", "users.delete" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" },
            PermissionNames = new[] { "users.read" },
            InverseSelection = true
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("users.update", "users.delete");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.update");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.delete");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "users.read");
    }

    [Test]
    public async Task Should_RemoveInversePermissions_When_RemoveModeAndInverseEnabled()
    {
        await using var context = CreateContext("batch-grant-remove-inverse-enabled");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.delete",
                Name = "users.delete",
                DisplayName = "users.delete",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.delete",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.update",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.delete",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update", "users.delete" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" },
            PermissionNames = new[] { "users.read" },
            InverseSelection = true,
            Mode = PermissionGrantMode.Remove
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("users.read");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.read");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "users.update");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "users.delete");
    }

    [Test]
    public async Task Should_UnionPermissionNamesAndResourceKeys_When_ReplaceModeWithMixedInput()
    {
        await using var context = CreateContext("batch-grant-mixed-replace");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "legacy.permission",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update", "reports.export" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "reports.export" },
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Replace
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("users.read", "users.update", "reports.export");
        context.RolePermissionBindings.Should().ContainSingle(item => item.RoleName == "admin" && item.PermissionName == "users.read" && item.ResourceId.HasValue);
        context.RolePermissionBindings.Should().ContainSingle(item => item.RoleName == "admin" && item.PermissionName == "users.update" && item.ResourceId.HasValue);
        context.RolePermissionBindings.Should().ContainSingle(item => item.RoleName == "admin" && item.PermissionName == "reports.export" && !item.ResourceId.HasValue);
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "legacy.permission");
    }

    [Test]
    public async Task Should_UnionPermissionNamesAndResourceKeys_When_AddModeWithMixedInput()
    {
        await using var context = CreateContext("batch-grant-mixed-add");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "permission:users.read",
            Name = "users.read",
            DisplayName = "users.read",
            ResourceType = 3,
            Module = "UserManagement",
            PermissionName = "users.read",
            ParentId = moduleResource.Id,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "base.permission",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "base.permission", "reports.export" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "reports.export" },
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Add
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("base.permission", "users.read", "reports.export");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "base.permission");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "users.read" && item.ResourceId.HasValue);
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "reports.export" && !item.ResourceId.HasValue);
    }

    [Test]
    public async Task Should_RemoveUnionOfPermissionNamesAndResourceKeys_When_RemoveModeWithMixedInput()
    {
        await using var context = CreateContext("batch-grant-mixed-remove");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.update",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "reports.export",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "base.permission",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update", "reports.export", "base.permission" });

        var result = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            PermissionNames = new[] { "reports.export" },
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Remove
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().BeEquivalentTo("base.permission");
        context.RolePermissionBindings.Should().ContainSingle(item => item.PermissionName == "base.permission");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "users.read");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "users.update");
        context.RolePermissionBindings.Should().NotContain(item => item.PermissionName == "reports.export");
    }

    [Test]
    public async Task Should_MatchFrontendReplaySequence_When_SelectInverseAndUncheckNode()
    {
        await using var context = CreateContext("batch-grant-frontend-replay-sequence");
        PermissionResource moduleResource = new()
        {
            ResourceKey = "module:UserManagement",
            Name = "UserManagement",
            DisplayName = "UserManagement",
            ResourceType = 1,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.PermissionResources.Add(moduleResource);
        await context.SaveChangesAsync();
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                ResourceKey = "permission:users.read",
                Name = "users.read",
                DisplayName = "users.read",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.read",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.update",
                Name = "users.update",
                DisplayName = "users.update",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.update",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new PermissionResource
            {
                ResourceKey = "permission:users.delete",
                Name = "users.delete",
                DisplayName = "users.delete",
                ResourceType = 3,
                Module = "UserManagement",
                PermissionName = "users.delete",
                ParentId = moduleResource.Id,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.read", "users.update", "users.delete" });

        var step1 = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Add
        }, CancellationToken.None);
        await context.SaveChangesAsync();
        step1.IsSuccess.Should().BeTrue();
        step1.Value!.PermissionNames.Should().BeEquivalentTo("users.read", "users.update", "users.delete");

        var step2 = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" },
            PermissionNames = new[] { "users.read" },
            InverseSelection = true,
            Mode = PermissionGrantMode.Replace
        }, CancellationToken.None);
        await context.SaveChangesAsync();
        step2.IsSuccess.Should().BeTrue();
        step2.Value!.PermissionNames.Should().BeEquivalentTo("users.update", "users.delete");

        var step3 = await handler.HandleAsync(new BatchGrantRolePermissionsCommand
        {
            RoleName = "admin",
            ResourceKeys = new[] { "module:UserManagement" },
            Mode = PermissionGrantMode.Remove
        }, CancellationToken.None);
        await context.SaveChangesAsync();
        step3.IsSuccess.Should().BeTrue();
        step3.Value!.PermissionNames.Should().BeEmpty();
        context.RolePermissionBindings.Should().BeEmpty();
    }

    private static BatchGrantRolePermissionsCommandHandler CreateHandler(AppDbContext context, IEnumerable<string> permissions)
    {
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(
            permissions.Select(item => new PermissionDefinition(item, "desc", "module")).ToArray());
        var sessionStore = new Mock<IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        return new BatchGrantRolePermissionsCommandHandler(context, unitOfWork, registry.Object, sessionStore.Object);
    }

    private static AppDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}


