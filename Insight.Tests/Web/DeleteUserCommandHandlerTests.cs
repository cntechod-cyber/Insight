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
public class DeleteUserCommandHandlerTests
{
    [Test]
    public async Task Should_DeleteUser_When_CommandValid()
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
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new DeleteUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new DeleteUserCommand
        {
            UserId = "u-001"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.UserAccounts.Should().ContainSingle(item => item.UserId == "u-001" && item.IsDeleted);
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync(
        AppDbContext context,
        DeleteUserCommandHandler handler,
        DeleteUserCommand command,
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
