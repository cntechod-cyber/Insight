using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class UpsertPermissionResourceCommandHandlerTests
{
    [Test]
    public async Task Should_CreateResource_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "menu:users",
            Name = "users",
            DisplayName = "用户",
            ResourceType = (int)PermissionResourceType.Menu,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.export" });

        var result = await ExecuteWithTransactionAsync(context, handler, new UpsertPermissionResourceCommand
        {
            ResourceKey = "button:users.export",
            Name = "users.export",
            DisplayName = "导出",
            ResourceType = PermissionResourceType.Button,
            Module = "UserManagement",
            PermissionName = "users.export",
            ParentResourceKey = "menu:users"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.PermissionResources.Should().ContainSingle(item => item.ResourceKey == "button:users.export");
    }

    [Test]
    public async Task Should_UpdateResource_When_ResourceExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "menu:users",
            Name = "users",
            DisplayName = "用户",
            ResourceType = (int)PermissionResourceType.Menu,
            Module = "UserManagement",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        context.PermissionResources.Add(new PermissionResource
        {
            ResourceKey = "data:users.scope",
            Name = "users.scope",
            DisplayName = "用户范围",
            ResourceType = (int)PermissionResourceType.Data,
            Module = "UserManagement",
            PermissionName = "users.scope",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new[] { "users.scope" });

        var result = await ExecuteWithTransactionAsync(context, handler, new UpsertPermissionResourceCommand
        {
            ResourceKey = "data:users.scope",
            Name = "users.scope",
            DisplayName = "用户范围(更新)",
            ResourceType = PermissionResourceType.Data,
            Module = "UserManagement",
            PermissionName = "users.scope",
            ParentResourceKey = "menu:users"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.PermissionResources.Should().ContainSingle(item => item.ResourceKey == "data:users.scope" && item.DisplayName == "用户范围(更新)");
    }

    private static UpsertPermissionResourceCommandHandler CreateHandler(AppDbContext context, IEnumerable<string> permissions)
    {
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var registry = new Mock<IModulePermissionRegistry>();
        registry.Setup(x => x.GetAll()).Returns(
            permissions.Select(item => new PermissionDefinition(item, "desc", "module")).ToArray());
        return new UpsertPermissionResourceCommandHandler(context, unitOfWork, registry.Object);
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.PermissionManagement.Models.PermissionResourceSummary>> ExecuteWithTransactionAsync(AppDbContext context, UpsertPermissionResourceCommandHandler handler, UpsertPermissionResourceCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await handler.HandleAsync(command, cancellationToken);
        if (result.IsSuccess)
        {
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        return result;
    }
}


