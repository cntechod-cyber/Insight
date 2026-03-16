using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class CreateRoleCommandHandlerTests
{
    [Test]
    public async Task Should_CreateRole_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new CreateRoleCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CreateRoleCommand
        {
            RoleName = "auditor",
            Description = "审计角色",
            DataScope = "All"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.RoleDefinitions.Should().ContainSingle(item => item.RoleName == "auditor" && item.DataScope.ToString() == "All");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.RoleManagement.Models.RoleSummary>> ExecuteWithTransactionAsync(AppDbContext context, CreateRoleCommandHandler handler, CreateRoleCommand command, CancellationToken cancellationToken)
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


