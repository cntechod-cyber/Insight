using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RevokeRolePermissionCommandHandlerTests
{
    [Test]
    public async Task Should_RevokePermission_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "users.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new RevokeRolePermissionCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(new global::Insight.Application.Core.Services.ModulePermissionScanner()),
            sessionStore.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new RevokeRolePermissionCommand
        {
            RoleName = "admin",
            PermissionName = "users.read"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().NotContain("users.read");
        context.ChangeTracker.Clear();
        context.RolePermissionBindings.Should().BeEmpty();
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.PermissionManagement.Models.RolePermissionSummary>> ExecuteWithTransactionAsync(AppDbContext context, RevokeRolePermissionCommandHandler handler, RevokeRolePermissionCommand command, CancellationToken cancellationToken)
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


