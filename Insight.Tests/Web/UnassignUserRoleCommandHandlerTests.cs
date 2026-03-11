using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class UnassignUserRoleCommandHandlerTests
{
    [Test]
    public async Task Should_UnassignRole_When_CommandValid()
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
            Roles = "admin,operator",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new UnassignUserRoleCommand
        {
            UserId = "u-001",
            RoleName = "operator"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().ContainSingle(item => item == "admin");
    }

    [Test]
    public async Task Should_ReturnFail_When_RoleNotAssigned()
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
            UserId = "u-002",
            DisplayName = "用户二",
            Email = "user2@test.local",
            Roles = "admin",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new UnassignUserRoleCommand
        {
            UserId = "u-002",
            RoleName = "operator"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ROLE_NOT_ASSIGNED");
    }

    [Test]
    public async Task Should_ReturnFail_When_UnassignAcrossDepartment()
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
            RoleName = "dept-admin",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Department,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-admin",
                DisplayName = "部门管理员",
                Email = "admin@test.local",
                Roles = "dept-admin",
                DepartmentId = 10,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserAccount
            {
                UserId = "u-target",
                DisplayName = "跨部门用户",
                Email = "target@test.local",
                Roles = "admin,operator",
                DepartmentId = 11,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var accessor = new CoreFlowRequestContextAccessor("u-admin", new[] { "dept-admin" }, "trace-4", true);
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object,
            accessor);

        var result = await ExecuteWithTransactionAsync(context, handler, new UnassignUserRoleCommand
        {
            UserId = "u-target",
            RoleName = "operator"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATA_SCOPE_FORBIDDEN");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync( AppDbContext context, UnassignUserRoleCommandHandler handler, UnassignUserRoleCommand command, CancellationToken cancellationToken)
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
