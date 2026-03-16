using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class UpdateRoleCommandHandlerTests
{
    [Test]
    public async Task Should_RenameRole_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "auditor",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "auditor",
            PermissionName = "users.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-001",
            DisplayName = "用户",
            Email = "user@test.local",
            Roles = "auditor,admin",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateRoleCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateRoleCommand
        {
            RoleName = "auditor",
            NewRoleName = "reviewer"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.RoleDefinitions.Should().ContainSingle(item => item.RoleName == "reviewer");
        context.RolePermissionBindings.Should().ContainSingle(item => item.RoleName == "reviewer" && item.PermissionName == "users.read");
        context.UserAccounts.Should().ContainSingle(item => item.UserId == "u-001" && item.Roles.Contains("reviewer"));
    }

    [Test]
    public async Task Should_UpdateDescription_When_DescriptionProvided()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "auditor",
            Description = "旧描述",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateRoleCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateRoleCommand
        {
            RoleName = "auditor",
            Description = "新描述"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Description.Should().Be("新描述");
    }

    [Test]
    public async Task Should_UpdateDataScope_When_DataScopeProvided()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "auditor",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateRoleCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateRoleCommand
        {
            RoleName = "auditor",
            DataScope = "All"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.DataScope.Should().Be("All");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.RoleManagement.Models.RoleSummary>> ExecuteWithTransactionAsync(AppDbContext context, UpdateRoleCommandHandler handler, UpdateRoleCommand command, CancellationToken cancellationToken)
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


