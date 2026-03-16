using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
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
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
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
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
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
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var accessor = new CoreFlowRequestContextAccessor("u-admin", new[] { "dept-admin" }, "trace-4", true);
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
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

    [Test]
    public async Task Should_ReturnFail_When_RequiredFieldsMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object);

        var userIdMissing = await handler.HandleAsync(new UnassignUserRoleCommand
        {
            UserId = " ",
            RoleName = "admin"
        }, CancellationToken.None);
        var roleMissing = await handler.HandleAsync(new UnassignUserRoleCommand
        {
            UserId = "u-1",
            RoleName = " "
        }, CancellationToken.None);

        userIdMissing.IsSuccess.Should().BeFalse();
        userIdMissing.ErrorCode.Should().Be("USER_ID_REQUIRED");
        roleMissing.IsSuccess.Should().BeFalse();
        roleMissing.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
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
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object);

        var result = await handler.HandleAsync(new UnassignUserRoleCommand
        {
            UserId = "u-missing",
            RoleName = "admin"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFail_When_UserRoleStringEmpty()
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
            UserId = "u-empty-role",
            DisplayName = "空角色用户",
            Email = "empty-role@test.local",
            Roles = "  ",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object);

        var result = await handler.HandleAsync(new UnassignUserRoleCommand
        {
            UserId = "u-empty-role",
            RoleName = "admin"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ROLE_NOT_ASSIGNED");
    }

    [Test]
    public async Task Should_ReturnFail_When_SelfScopeTargetOtherUser()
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
            RoleName = "self-admin",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Self,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-self",
                DisplayName = "本人管理员",
                Email = "self@test.local",
                Roles = "self-admin",
                DepartmentId = 10,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserAccount
            {
                UserId = "u-target-self",
                DisplayName = "目标用户",
                Email = "target-self@test.local",
                Roles = "admin,operator",
                DepartmentId = 10,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var sessionStore = new Mock<Insight.Application.Core.Interfaces.IUserPermissionSessionVersionStore>();
        sessionStore.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var accessor = new CoreFlowRequestContextAccessor("u-self", new[] { "self-admin" }, "trace-self-unassign", true);
        var handler = new UnassignUserRoleCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            sessionStore.Object,
            accessor);

        var result = await handler.HandleAsync(new UnassignUserRoleCommand
        {
            UserId = "u-target-self",
            RoleName = "operator"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATA_SCOPE_FORBIDDEN");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync(AppDbContext context, UnassignUserRoleCommandHandler handler, UnassignUserRoleCommand command, CancellationToken cancellationToken)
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


