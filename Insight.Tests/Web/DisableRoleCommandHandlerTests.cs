using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class DisableRoleCommandHandlerTests
{
    [Test]
    public async Task Should_DisableRole_When_CommandValid()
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
            Status = RoleStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new DisableRoleCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new DisableRoleCommand
        {
            RoleName = "auditor"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.RoleDefinitions.Should().ContainSingle(item => item.RoleName == "auditor" && item.Status == RoleStatus.Disabled);
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.RoleManagement.Models.RoleSummary>> ExecuteWithTransactionAsync(AppDbContext context, DisableRoleCommandHandler handler, DisableRoleCommand command, CancellationToken cancellationToken)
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


