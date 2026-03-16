using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using NUnit.Framework;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Results.Interfaces;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class BatchDisableUsersCommandHandlerTests
{
    [Test]
    public async Task Should_DisableUsers_When_ValidUserIdsProvided()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create test users
        var user1 = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        var user2 = new UserAccount
        {
            UserId = "user002",
            DisplayName = "李四",
            Email = "lisi@example.com",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.AddRange(user1, user2);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new BatchDisableUsersCommandHandler(context, unitOfWork);
        var command = new BatchDisableUsersCommand
        {
            UserIds = new List<string> { "user001", "user002" }
        };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(2);
        
        context.UserAccounts.First(u => u.UserId == "user001").Status.Should().Be(UserStatus.Disabled);
        context.UserAccounts.First(u => u.UserId == "user002").Status.Should().Be(UserStatus.Disabled);
    }

    [Test]
    public async Task Should_ReturnZero_When_NoValidUserIds()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new BatchDisableUsersCommandHandler(context, unitOfWork);
        var command = new BatchDisableUsersCommand
        {
            UserIds = new List<string> { "  ", "", null! }
        };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_IDS_REQUIRED");
    }

    [Test]
    public async Task Should_DisableOnlyExistingUsers_When_MixedValidAndInvalidIds()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create only one user
        var user1 = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user1);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new BatchDisableUsersCommandHandler(context, unitOfWork);
        var command = new BatchDisableUsersCommand
        {
            UserIds = new List<string> { "user001", "nonexistent" }
        };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(1);
        context.UserAccounts.First(u => u.UserId == "user001").Status.Should().Be(UserStatus.Disabled);
    }

    [Test]
    public async Task Should_IgnoreDuplicates_When_DuplicateUserIdsProvided()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create test user
        var user1 = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user1);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new BatchDisableUsersCommandHandler(context, unitOfWork);
        var command = new BatchDisableUsersCommand
        {
            UserIds = new List<string> { "user001", "USER001", "user001" }
        };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(1);
    }

    [Test]
    public async Task Should_NotDisableDeletedUsers_When_UserMarkedAsDeleted()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create deleted user
        var user1 = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = UserStatus.Active,
            IsDeleted = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user1);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new BatchDisableUsersCommandHandler(context, unitOfWork);
        var command = new BatchDisableUsersCommand
        {
            UserIds = new List<string> { "user001" }
        };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(0);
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


