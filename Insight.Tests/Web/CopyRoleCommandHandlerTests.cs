using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class CopyRoleCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_SourceRoleMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new CopyRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CopyRoleCommand
        {
            SourceRoleName = "admin",
            NewRoleName = "admin-copy"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFailure_When_TargetRoleExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.AddRange(
            new RoleDefinition
            {
                RoleName = "admin",
                Status = RoleStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new RoleDefinition
            {
                RoleName = "admin-copy",
                Status = RoleStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new CopyRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CopyRoleCommand
        {
            SourceRoleName = "admin",
            NewRoleName = "admin-copy"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_CONFLICT");
    }

    [Test]
    public async Task Should_CopyRoleAndPermissions_When_CommandValid()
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
            RoleName = "admin",
            Description = "管理员",
            Status = RoleStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.RolePermissionBindings.AddRange(
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "users.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new RolePermissionBinding
            {
                RoleName = "admin",
                PermissionName = "roles.read",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new CopyRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CopyRoleCommand
        {
            SourceRoleName = "admin",
            NewRoleName = "admin-copy"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.RoleName.Should().Be("admin-copy");
        context.RoleDefinitions.Should().ContainSingle(item => item.RoleName == "admin-copy");
        context.RolePermissionBindings.Should().ContainSingle(
            item => item.RoleName == "admin-copy" && item.PermissionName == "users.read");
        context.RolePermissionBindings.Should().ContainSingle(
            item => item.RoleName == "admin-copy" && item.PermissionName == "roles.read");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.RoleManagement.Models.RoleSummary>>
        ExecuteWithTransactionAsync(
        AppDbContext context,
        CopyRoleCommandHandler handler,
        CopyRoleCommand command,
        CancellationToken cancellationToken)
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
