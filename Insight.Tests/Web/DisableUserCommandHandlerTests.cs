using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class DisableUserCommandHandlerTests
{
    [Test]
    public async Task Should_DisableUser_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-001",
            DisplayName = "用户",
            Email = "user@test.local",
            Roles = "user",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new DisableUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new DisableUserCommand
        {
            UserId = "u-001"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Status.Should().Be(UserStatus.Disabled.ToString());
    }

    [Test]
    public async Task Should_ReturnFail_When_UserIdMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new DisableUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await handler.HandleAsync(new DisableUserCommand
        {
            UserId = " "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFail_When_UserNotFound()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new DisableUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await handler.HandleAsync(new DisableUserCommand
        {
            UserId = "u-not-found"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_TrimUserIdAndDeserializeRoles_When_DisablingUser()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-role",
            DisplayName = "角色用户",
            Email = "role@test.local",
            Roles = "admin, admin,operator",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new DisableUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new DisableUserCommand
        {
            UserId = "  u-role  "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().BeEquivalentTo(new[] { "admin", "operator" });
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync(AppDbContext context, DisableUserCommandHandler handler, DisableUserCommand command, CancellationToken cancellationToken)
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


