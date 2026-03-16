using FluentAssertions;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 授予角色权限命令处理器测试。
/// </summary>
[TestFixture]
public class GrantRolePermissionCommandHandlerTests
{
    /// <summary>
    /// 测试命令有效时成功授予权限。
    /// </summary>
    [Test]
    public async Task Should_GrantPermission_When_CommandIsValid()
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
        var handler = new GrantRolePermissionCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(new global::Insight.Application.Core.Services.ModulePermissionScanner()),
            sessionStore.Object);
        var command = new GrantRolePermissionCommand
        {
            RoleName = "admin",
            PermissionName = "users.read"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PermissionNames.Should().Contain("users.read");
        context.ChangeTracker.Clear();
        context.RolePermissionBindings.Should().ContainSingle(item => item.RoleName == "admin" && item.PermissionName == "users.read");
    }

    /// <summary>
    /// 测试权限不存在时返回失败结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnFail_When_PermissionDoesNotExist()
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
        var handler = new GrantRolePermissionCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new global::Insight.Application.Core.Services.ModulePermissionRegistry(new global::Insight.Application.Core.Services.ModulePermissionScanner()),
            sessionStore.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new GrantRolePermissionCommand
        {
            RoleName = "admin",
            PermissionName = "permissions.invalid"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PERMISSION_NOT_FOUND");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.PermissionManagement.Models.RolePermissionSummary>> ExecuteWithTransactionAsync(AppDbContext context, GrantRolePermissionCommandHandler handler, GrantRolePermissionCommand command, CancellationToken cancellationToken)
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


