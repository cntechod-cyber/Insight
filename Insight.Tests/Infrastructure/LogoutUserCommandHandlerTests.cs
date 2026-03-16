using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using NUnit.Framework;
using Insight.Application.Modules.Auth.Commands;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Shared.Cryptography;
using Insight.Shared.Results.Interfaces;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class LogoutUserCommandHandlerTests
{
    [Test]
    public async Task Should_LogoutSuccessfully_When_ValidTokenProvided()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create active session
        var token = "valid-session-token";
        var tokenHash = HashHelper.Sha256(token);
        var session = new UserSession
        {
            UserId = "user001",
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        context.UserSessions.Add(session);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = token };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        
        var updatedSession = context.UserSessions.First(s => s.TokenHash == tokenHash);
        updatedSession.RevokedAtUtc.Should().NotBeNull();
    }

    [Test]
    public async Task Should_ReturnFailure_When_TokenIsEmpty()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = "" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SESSION_TOKEN_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailure_When_SessionNotFound()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = "nonexistent-token" };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SESSION_INVALID");
    }

    [Test]
    public async Task Should_ReturnFailure_When_SessionAlreadyRevoked()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create already revoked session
        var token = "revoked-session-token";
        var tokenHash = HashHelper.Sha256(token);
        var session = new UserSession
        {
            UserId = "user001",
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = DateTime.UtcNow.AddHours(-1),
            CreatedBy = "system"
        };
        context.UserSessions.Add(session);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = token };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SESSION_INVALID");
    }

    [Test]
    public async Task Should_ReturnFailure_When_SessionExpired()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create expired session
        var token = "expired-session-token";
        var tokenHash = HashHelper.Sha256(token);
        var session = new UserSession
        {
            UserId = "user001",
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow.AddHours(-3),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(-1), // Expired
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        context.UserSessions.Add(session);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = token };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SESSION_INVALID");
    }

    [Test]
    public async Task Should_HandleTokenWithWhitespace_When_TokenHasLeadingOrTrailingSpaces()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;

        // Arrange: Create session
        var token = "  valid-token  ";
        var tokenHash = HashHelper.Sha256(token.Trim());
        var session = new UserSession
        {
            UserId = "user001",
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            RevokedAtUtc = null,
            CreatedBy = "system"
        };
        context.UserSessions.Add(session);
        await context.SaveChangesAsync();

        var unitOfWork = new Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        var handler = new LogoutUserCommandHandler(context, unitOfWork);
        var command = new LogoutUserCommand { Token = token };

        // Act
        var result = await handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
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


