using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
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
        await SeedRolesAsync(context);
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
        await SeedRolesAsync(context);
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

    [Test]
    public async Task Should_ReturnConflict_When_EmailExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        await context.UserAccounts.AddAsync(new UserAccount
        {
            UserId = "u-existing",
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
            UserId = "u-new",
            DisplayName = "新用户",
            Email = "dup@test.local",
            Roles = new[] { "user" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_EMAIL_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnFailure_When_RequiredFieldsMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        var handler = new CreateUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result1 = await handler.HandleAsync(new CreateUserCommand
        {
            UserId = " ",
            DisplayName = "name",
            Email = "email@test.local",
            Roles = new[] { "user" }
        }, CancellationToken.None);
        var result2 = await handler.HandleAsync(new CreateUserCommand
        {
            UserId = "u-req",
            DisplayName = " ",
            Email = "email@test.local",
            Roles = new[] { "user" }
        }, CancellationToken.None);
        var result3 = await handler.HandleAsync(new CreateUserCommand
        {
            UserId = "u-req",
            DisplayName = "name",
            Email = " ",
            Roles = new[] { "user" }
        }, CancellationToken.None);

        result1.ErrorCode.Should().Be("USER_ID_REQUIRED");
        result2.ErrorCode.Should().Be("USER_DISPLAY_NAME_REQUIRED");
        result3.ErrorCode.Should().Be("USER_EMAIL_REQUIRED");
    }

    [Test]
    public async Task Should_DefaultRoles_When_NoRolesProvided()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        var handler = new CreateUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CreateUserCommand
        {
            UserId = "u-role",
            DisplayName = "用户",
            Email = "role@test.local",
            Roles = Array.Empty<string>()
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().ContainSingle(role => role == "user");
    }

    [Test]
    public async Task Should_ReturnFail_When_RoleNotFound()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        var handler = new CreateUserCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new CreateUserCommand
        {
            UserId = "u-role-missing",
            DisplayName = "用户",
            Email = "missing@test.local",
            Roles = new[] { "missing-role" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFail_When_CreateUserAcrossDepartment()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "dept-admin",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Department,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-admin",
            DisplayName = "部门管理员",
            Email = "admin@test.local",
            Roles = "dept-admin",
            DepartmentId = 10,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-admin", new[] { "dept-admin" }, "trace-1", true);
        var handler = new CreateUserCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            accessor);

        var result = await ExecuteWithTransactionAsync(context, handler, new CreateUserCommand
        {
            UserId = "u-cross",
            DisplayName = "跨部门用户",
            Email = "cross@test.local",
            Roles = new[] { "user" },
            DepartmentId = 11
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATA_SCOPE_FORBIDDEN");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync( AppDbContext context, CreateUserCommandHandler handler, CreateUserCommand command, CancellationToken cancellationToken)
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

    private static async Task SeedRolesAsync(AppDbContext context)
    {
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
                RoleName = "operator",
                Status = RoleStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new RoleDefinition
            {
                RoleName = "user",
                Status = RoleStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
    }
}
