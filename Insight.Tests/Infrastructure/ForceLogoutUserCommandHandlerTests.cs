using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using NUnit.Framework;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Moq;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class ForceLogoutUserCommandHandlerTests
{
    [Test]
    public async Task Should_ForceLogoutSuccessfully_When_ValidUserId()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create user and active sessions
        var user = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = Insight.Models.Enums.UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user);
        
        var session1 = new UserSession
        {
            UserId = "user001",
            TokenHash = "hash1",
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        var session2 = new UserSession
        {
            UserId = "user001",
            TokenHash = "hash2",
            CreatedAt = DateTime.UtcNow.AddMinutes(-30),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        context.UserSessions.AddRange(session1, session2);
        await context.SaveChangesAsync();

        var sessionVersionStoreMock = new Mock<IUserPermissionSessionVersionStore>();
        sessionVersionStoreMock.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("new-version");

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ForceLogoutUserCommandHandler(context, unitOfWork, sessionVersionStoreMock.Object);
        var command = new ForceLogoutUserCommand { UserId = "user001" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        
        context.UserSessions.First(s => s.TokenHash == "hash1").RevokedAtUtc.Should().NotBeNull();
        context.UserSessions.First(s => s.TokenHash == "hash2").RevokedAtUtc.Should().NotBeNull();
        sessionVersionStoreMock.Verify(x => x.RefreshAsync("user001", "ForceLogout", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_ReturnFailure_When_UserIdIsEmpty()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        var sessionVersionStoreMock = new Mock<IUserPermissionSessionVersionStore>();
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ForceLogoutUserCommandHandler(context, unitOfWork, sessionVersionStoreMock.Object);
        var command = new ForceLogoutUserCommand { UserId = "" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_UserNotFound()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        var sessionVersionStoreMock = new Mock<IUserPermissionSessionVersionStore>();
        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ForceLogoutUserCommandHandler(context, unitOfWork, sessionVersionStoreMock.Object);
        var command = new ForceLogoutUserCommand { UserId = "nonexistent" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_RevokeOnlyActiveSessions_When_UserHasMixedSessionStates()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create user with active and already revoked sessions
        var user = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = Insight.Models.Enums.UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user);
        
        var activeSession = new UserSession
        {
            UserId = "user001",
            TokenHash = "active-hash",
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        var revokedSession = new UserSession
        {
            UserId = "user001",
            TokenHash = "revoked-hash",
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(-1),
            RevokedAtUtc = DateTime.UtcNow.AddHours(-1),
            CreatedBy = "system"
        };
        context.UserSessions.AddRange(activeSession, revokedSession);
        await context.SaveChangesAsync();

        var sessionVersionStoreMock = new Mock<IUserPermissionSessionVersionStore>();
        sessionVersionStoreMock.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("new-version");

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ForceLogoutUserCommandHandler(context, unitOfWork, sessionVersionStoreMock.Object);
        var command = new ForceLogoutUserCommand { UserId = "user001" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        context.UserSessions.First(s => s.TokenHash == "active-hash").RevokedAtUtc.Should().NotBeNull();
        context.UserSessions.First(s => s.TokenHash == "revoked-hash").RevokedAtUtc.Should().NotBeNull(); // Already revoked
    }

    [Test]
    public async Task Should_Success_When_UserHasNoActiveSessions()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create user without sessions
        var user = new UserAccount
        {
            UserId = "user001",
            DisplayName = "张三",
            Email = "zhangsan@example.com",
            Status = Insight.Models.Enums.UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        var sessionVersionStoreMock = new Mock<IUserPermissionSessionVersionStore>();
        sessionVersionStoreMock.Setup(x => x.RefreshAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("new-version");

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new ForceLogoutUserCommandHandler(context, unitOfWork, sessionVersionStoreMock.Object);
        var command = new ForceLogoutUserCommand { UserId = "user001" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        sessionVersionStoreMock.Verify(x => x.RefreshAsync("user001", "ForceLogout", It.IsAny<CancellationToken>()), Times.Once);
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


