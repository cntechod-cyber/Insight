using FluentAssertions;
using Insight.Application.Modules.Auth.Options;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class ImportUsersCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_UsersEmpty()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users = Array.Empty<ImportUserItem>()
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IMPORT_EMPTY");
    }

    [Test]
    public async Task Should_ReturnFailure_When_DuplicateUserIdExistsInRequest()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users =
            [
                CreateItem("u-dup", "dup1@test.local"),
                CreateItem("u-dup", "dup2@test.local")
            ]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IMPORT_DUPLICATE_ID");
    }

    [Test]
    public async Task Should_ReturnFailure_When_DuplicateEmailExistsInRequest()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users =
            [
                CreateItem("u-a", "dup@test.local"),
                CreateItem("u-b", "dup@test.local")
            ]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IMPORT_DUPLICATE_EMAIL");
    }

    [Test]
    public async Task Should_ReturnFailure_When_UserIdConflictsWithExistingUser()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-existing",
            DisplayName = "已存在",
            Email = "existing@test.local",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users = [CreateItem("u-existing", "new@test.local")]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IMPORT_USERID_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnFailure_When_EmailConflictsWithExistingUser()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-existing",
            DisplayName = "已存在",
            Email = "conflict@test.local",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users = [CreateItem("u-new", "conflict@test.local")]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IMPORT_EMAIL_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnFailure_When_DepartmentInvalid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ImportUsersCommandHandler(context, unitOfWork);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users = [CreateItem("u-dept", "dept@test.local", departmentId: 999)]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnFailure_When_PasswordWeak()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var options = Options.Create(new AuthSecurityOptions
        {
            MinimumPasswordLength = 8,
            RequireLetter = true,
            RequireDigit = true
        });
        var handler = new ImportUsersCommandHandler(context, unitOfWork, options);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users = [CreateItem("u-weak", "weak@test.local", password: "12345678")]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PASSWORD_WEAK");
    }

    [Test]
    public async Task Should_ImportUsersAndUseDefaultRole_When_RolesEmpty()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.Departments.Add(new Department
        {
            DepartmentCode = "DEV",
            Name = "研发部",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();

        int departmentId = context.Departments.Single().Id;
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var options = Options.Create(new AuthSecurityOptions
        {
            MinimumPasswordLength = 8,
            RequireLetter = true,
            RequireDigit = true
        });
        var handler = new ImportUsersCommandHandler(context, unitOfWork, options);

        var result = await handler.HandleAsync(new ImportUsersCommand
        {
            Users =
            [
                new ImportUserItem(
                    "  u-ok  ",
                    " 测试用户 ",
                    " ok@test.local ",
                    Array.Empty<string>(),
                    " 13800000000 ",
                    " http://avatar.local/ok ",
                    departmentId,
                    "Abc12345")
            ]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        result.Value.Single().UserId.Should().Be("u-ok");
        result.Value.Single().Roles.Should().ContainSingle().Which.Should().Be("user");

        UserAccount entity = context.UserAccounts.Local.Single(x => x.UserId == "u-ok");
        entity.DisplayName.Should().Be("测试用户");
        entity.Email.Should().Be("ok@test.local");
        entity.PhoneNumber.Should().Be("13800000000");
        entity.AvatarUrl.Should().Be("http://avatar.local/ok");
        entity.DepartmentId.Should().Be(departmentId);
        entity.PasswordHash.Should().NotBeNullOrWhiteSpace();
        entity.PasswordSalt.Should().NotBeNullOrWhiteSpace();
    }

    private static ImportUserItem CreateItem(string userId, string email, int? departmentId = null, string? password = null)
    {
        return new ImportUserItem(
            userId,
            "测试用户",
            email,
            new[] { "admin" },
            null,
            null,
            departmentId,
            password);
    }

    private static async Task<(SqliteConnection Connection, AppDbContext Context)> CreateDbContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return (connection, context);
    }
}


