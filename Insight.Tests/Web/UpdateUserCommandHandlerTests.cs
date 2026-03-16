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
public class UpdateUserCommandHandlerTests
{
    [Test]
    public async Task Should_UpdateUser_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedRolesAsync(context);
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-001",
            DisplayName = "旧用户",
            Email = "old@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-001",
            DisplayName = "新用户",
            Email = "new@test.local",
            Roles = new[] { "admin", "operator" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.DisplayName.Should().Be("新用户");
        result.Value.Email.Should().Be("new@test.local");
        result.Value.Roles.Should().BeEquivalentTo(new[] { "admin", "operator" });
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
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-001",
                DisplayName = "用户一",
                Email = "dup@test.local",
                Roles = "user",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new UserAccount
            {
                UserId = "u-002",
                DisplayName = "用户二",
                Email = "second@test.local",
                Roles = "user",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-002",
            Email = "dup@test.local"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_EMAIL_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnFail_When_NoFieldsProvided()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-001"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_UPDATE_EMPTY");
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
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-003",
            DisplayName = "用户三",
            Email = "u003@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-003",
            Roles = new[] { "missing-role" }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFail_When_UpdateUserAcrossDepartment()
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
                UserId = "u-other",
                DisplayName = "其他部门用户",
                Email = "other@test.local",
                Roles = "user",
                DepartmentId = 11,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-admin", new[] { "dept-admin" }, "trace-2", true);
        var handler = new UpdateUserCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            accessor);

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-other",
            DisplayName = "被拦截更新"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATA_SCOPE_FORBIDDEN");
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
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = " ",
            DisplayName = "新用户"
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
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-not-found",
            DisplayName = "新用户"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFail_When_DisplayNameWhitespace()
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
            UserId = "u-100",
            DisplayName = "旧用户",
            Email = "u100@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-100",
            DisplayName = "   "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_DISPLAY_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFail_When_EmailWhitespace()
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
            UserId = "u-101",
            DisplayName = "旧用户",
            Email = "u101@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-101",
            Email = "  "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_EMAIL_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFail_When_RolesEmptyAfterNormalization()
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
            UserId = "u-102",
            DisplayName = "旧用户",
            Email = "u102@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-102",
            Roles = new[] { " ", string.Empty }
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ROLES_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFail_When_DepartmentNotFound()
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
            UserId = "u-103",
            DisplayName = "旧用户",
            Email = "u103@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-103",
            DepartmentId = 999
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_UpdatePhoneAvatarAndDepartment_When_CommandValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Departments.Add(new Department
        {
            DepartmentCode = "DEV",
            Name = "研发部",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-104",
            DisplayName = "旧用户",
            Email = "u104@test.local",
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        int departmentId = context.Departments.Single().Id;
        var handler = new UpdateUserCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-104",
            PhoneNumber = " 13800138000 ",
            AvatarUrl = " http://avatar.local/u104 ",
            DepartmentId = departmentId
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        context.ChangeTracker.Clear();
        UserAccount entity = await context.UserAccounts.SingleAsync(item => item.UserId == "u-104");
        entity.PhoneNumber.Should().Be("13800138000");
        entity.AvatarUrl.Should().Be("http://avatar.local/u104");
        entity.DepartmentId.Should().Be(departmentId);
    }

    [Test]
    public async Task Should_ReturnFail_When_AuthenticatedScopeUserIdEmpty()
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
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-105",
            DisplayName = "旧用户",
            Email = "u105@test.local",
            Roles = "user",
            DepartmentId = 10,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor(" ", new[] { "dept-admin" }, "trace-empty-user", true);
        var handler = new UpdateUserCommandHandler(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            accessor);

        var result = await ExecuteWithTransactionAsync(context, handler, new UpdateUserCommand
        {
            UserId = "u-105",
            DisplayName = "被拒绝更新"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DATA_SCOPE_FORBIDDEN");
    }

    private static async Task<Insight.Shared.Results.Interfaces.IResult<Insight.Application.Modules.UserManagement.Models.UserSummary>> ExecuteWithTransactionAsync(AppDbContext context, UpdateUserCommandHandler handler, UpdateUserCommand command, CancellationToken cancellationToken)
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


