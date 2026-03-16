using FluentAssertions;
using Insight.Application.Core.Behaviors;
using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Infrastructure.Modules.SystemManagement.Services.Transaction;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Security.Cryptography;

namespace Insight.Tests.Web;

[TestFixture]
public class RecoverSystemCommandHandlerTests
{
    [Test]
    public async Task Should_CreateHardwareProfile_When_TokenAndAdminKeyAreValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        await SeedRecoveryTokenAsync(context, "recover-token-001");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-001");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);
        var command = new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-001",
            IdempotencyKey = "recover-1"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        context.HardwareProfiles.Should().ContainSingle(x => x.Fingerprint == "hw-test-001");
        context.RecoveryTokens.Should().ContainSingle(x => x.Token == "recover-token-001" && x.ConsumedAt != null);
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_TokenIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-002");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);
        var command = new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "invalid-token",
            IdempotencyKey = "recover-2"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_TokenFormatIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-002");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);
        var command = new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "bad token",
            IdempotencyKey = "recover-token-format"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID_FORMAT");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_HardwareFingerprintFormatIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        await SeedRecoveryTokenAsync(context, "recover-token-format-001");
        Mock<IServerHardwareDetector> detector = CreateDetector("bad fingerprint");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);
        var command = new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-format-001",
            IdempotencyKey = "recover-fingerprint-format"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("HARDWARE_FINGERPRINT_INVALID");
    }

    [Test]
    public async Task Should_ConsumeTokenOnlyOnce_When_RepeatedRecoveryRequested()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        await SeedRecoveryTokenAsync(context, "recover-token-once");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-once");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var first = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-once",
            IdempotencyKey = "recover-once-1"
        }, CancellationToken.None);

        var second = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-once",
            IdempotencyKey = "recover-once-2"
        }, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeFalse();
        second.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID");
    }

    [Test]
    public async Task Should_ReturnLocked_When_AdminKeyFailedTooManyTimes()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        for (int index = 0; index < 5; index++)
        {
            await SeedRecoveryTokenAsync(context, $"recover-token-003-{index}");
        }
        var failureCounter = new InMemoryFailureCounter();
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-003");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            failureCounter,
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        for (int index = 0; index < 4; index++)
        {
            var failed = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
            {
                AdminKey = "wrong-key",
                RecoveryToken = $"recover-token-003-{index}",
                IdempotencyKey = $"recover-failed-{index}"
            }, CancellationToken.None);

            failed.IsSuccess.Should().BeFalse();
            failed.ErrorCode.Should().Be("ADMIN_KEY_INVALID");
        }

        var locked = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "wrong-key",
            RecoveryToken = "recover-token-003-4",
            IdempotencyKey = "recover-failed-5"
        }, CancellationToken.None);

        locked.IsSuccess.Should().BeFalse();
        locked.ErrorCode.Should().Be("ADMIN_KEY_LOCKED");
    }

    [Test]
    public async Task Should_NotConsumeToken_When_AdminKeyIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        await SeedRecoveryTokenAsync(context, "recover-token-not-consume");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-004");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var failed = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "wrong-key",
            RecoveryToken = "recover-token-not-consume",
            IdempotencyKey = "recover-wrong-admin"
        }, CancellationToken.None);

        failed.IsSuccess.Should().BeFalse();
        failed.ErrorCode.Should().Be("ADMIN_KEY_INVALID");
        context.ChangeTracker.Clear();
        context.RecoveryTokens.Should().ContainSingle(x => x.Token == "recover-token-not-consume" && x.ConsumedAt == null);
    }

    [Test]
    public async Task Should_ReturnInProgress_When_RecoverFlowLockNotAcquired()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-001");
        await SeedRecoveryTokenAsync(context, "recover-token-lock-fail");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-005");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new AlwaysNotAcquiredDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var failed = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-lock-fail",
            IdempotencyKey = "recover-lock-fail"
        }, CancellationToken.None);

        failed.IsSuccess.Should().BeFalse();
        failed.ErrorCode.Should().Be("RECOVERY_IN_PROGRESS");
    }

    [Test]
    public async Task Should_ReturnRequiredError_When_AdminKeyMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-required-admin");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = " ",
            RecoveryToken = "recover-token-required",
            IdempotencyKey = "recover-required-admin"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ADMIN_KEY_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnRequiredError_When_RecoveryTokenMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-key-required");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-required-token");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "admin-key-required",
            RecoveryToken = " ",
            IdempotencyKey = "recover-required-token"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_REQUIRED");
    }

    [Test]
    public async Task Should_UpdateExistingHardwareProfile_When_RecoverySucceeded()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        DateTime originSeenTime = DateTime.UtcNow.AddDays(-1);
        await context.HardwareProfiles.AddAsync(new HardwareProfile
        {
            Fingerprint = "hw-test-update",
            MachineName = "machine-old",
            LastSeenAtUtc = originSeenTime,
            CreatedAt = originSeenTime,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        await SeedAdminKeyAsync(context, "admin-key-update");
        await SeedRecoveryTokenAsync(context, "recover-token-update");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-test-update");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new RecoverSystemCommand
        {
            AdminKey = "admin-key-update",
            RecoveryToken = "recover-token-update",
            IdempotencyKey = "recover-update-profile"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        HardwareProfile profile = await context.HardwareProfiles.SingleAsync(x => x.Fingerprint == "hw-test-update");
        profile.UpdatedBy.Should().Be("system");
        profile.LastSeenAtUtc.Should().BeAfter(originSeenTime);
    }

    [Test]
    public async Task Should_ConsumeToken_When_UsingInMemoryProvider()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"recover-inmemory-{Guid.NewGuid():N}")
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-inmemory");
        await SeedRecoveryTokenAsync(context, "recover-inmemory");
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-inmemory-001");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await handler.HandleAsync(new RecoverSystemCommand
        {
            AdminKey = "admin-inmemory",
            RecoveryToken = "recover-inmemory",
            IdempotencyKey = "recover-inmemory-1"
        }, CancellationToken.None);

        await context.SaveChangesAsync();
        result.IsSuccess.Should().BeTrue();
        context.ChangeTracker.Clear();
        context.RecoveryTokens.Should().ContainSingle(x => x.Token == "recover-inmemory" && x.ConsumedAt != null);
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_TokenExpired_InMemoryProvider()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"recover-inmemory-expired-{Guid.NewGuid():N}")
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-inmemory-expired");
        await context.RecoveryTokens.AddAsync(new RecoveryToken
        {
            Token = "recover-expired",
            ExpiresAt = DateTime.UtcNow.AddMinutes(-5),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-inmemory-002");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            new InMemoryDistributedLock(),
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await handler.HandleAsync(new RecoverSystemCommand
        {
            AdminKey = "admin-inmemory-expired",
            RecoveryToken = "recover-expired",
            IdempotencyKey = "recover-inmemory-expired"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_TokenLockNotAcquired_InMemoryProvider()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"recover-inmemory-lock-{Guid.NewGuid():N}")
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-inmemory-lock");
        await SeedRecoveryTokenAsync(context, "recover-inmemory-lock");
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.Is<string>(resource => resource.StartsWith("recover-flow:", StringComparison.Ordinal)),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new global::Insight.Tests.Infrastructure.TestDistributedLockHandle(true));
        distributedLock
            .Setup(x => x.AcquireAsync(
                It.Is<string>(resource => resource.StartsWith("recover-token:", StringComparison.Ordinal)),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new global::Insight.Tests.Infrastructure.TestDistributedLockHandle(false));
        Mock<IServerHardwareDetector> detector = CreateDetector("hw-inmemory-003");
        var handler = new RecoverSystemCommandHandler(
            context,
            new AdminKeyService(context),
            new InMemoryFailureCounter(),
            distributedLock.Object,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            detector.Object);

        var result = await handler.HandleAsync(new RecoverSystemCommand
        {
            AdminKey = "admin-inmemory-lock",
            RecoveryToken = "recover-inmemory-lock",
            IdempotencyKey = "recover-inmemory-lock-1"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID");
    }

    private static async Task SeedAdminKeyAsync(AppDbContext context, string plainText)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            plainText,
            saltBytes,
            310000,
            HashAlgorithmName.SHA256,
            32);

        await context.AdminKeys.AddAsync(new AdminKey
        {
            KeyHash = Convert.ToBase64String(hashBytes),
            Salt = Convert.ToBase64String(saltBytes),
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test",
            IsRevoked = false
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedRecoveryTokenAsync(AppDbContext context, string token)
    {
        await context.RecoveryTokens.AddAsync(new RecoveryToken
        {
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
    }

    private static Mock<IServerHardwareDetector> CreateDetector(string? fingerprint)
    {
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = fingerprint });
        return detector;
    }

    private static async Task<IResult<SystemRecoverResult>> ExecuteWithTransactionAsync(AppDbContext context, RecoverSystemCommandHandler handler, RecoverSystemCommand command, CancellationToken cancellationToken)
    {
        var logger = new Mock<ILogger<TransactionBehavior<RecoverSystemCommand, IResult<SystemRecoverResult>>>>();
        var transactionManager = new TransactionManager(context);
        var behavior = new TransactionBehavior<RecoverSystemCommand, IResult<SystemRecoverResult>>(
            logger.Object,
            transactionManager);
        return await behavior.Handle(command, () => handler.HandleAsync(command, cancellationToken), cancellationToken);
    }

}


