using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class CreateUserCommandHandlerTests
{
    [Test]
    public async Task Should_CreateUser_When_CommandIsValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new CreateUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));
        var command = new CreateUserCommand
        {
            UserId = "u-001",
            DisplayName = "测试用户",
            Email = "u001@test.local",
            Roles = new[] { "admin", "operator" }
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("u-001");
        context.ChangeTracker.Clear();
        context.UserAccounts.Should().ContainSingle(x => x.UserId == "u-001");
    }

    [Test]
    public async Task Should_ReturnConflict_When_UserIdExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.UserAccounts.AddAsync(new UserAccount
        {
            UserId = "u-dup",
            DisplayName = "已存在用户",
            Email = "dup@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new CreateUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CreateUserCommand
        {
            UserId = "u-dup",
            DisplayName = "重复用户",
            Email = "new@test.local",
            Roles = new[] { "user" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_CONFLICT");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync(
        AppDbContext context,
        CreateUserCommandHandler handler,
        CreateUserCommand command,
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
