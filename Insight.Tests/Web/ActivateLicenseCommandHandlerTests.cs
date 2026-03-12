using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Commands;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Services.Handlers;
using Insight.Infrastructure.Services.Transaction;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Results.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using License = Insight.Models.Entities.License;

namespace Insight.Tests.Web;

[TestFixture]
public class ActivateLicenseCommandHandlerTests
{
    [Test]
    public async Task Should_CreateActiveLicense_When_LicenseDoesNotExist()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-001",
            HardwareFingerprint = "hw-lic-001",
            IdempotencyKey = "lic-1"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.Licenses.Should().ContainSingle(x => x.LicenseKey == "LIC-001" && x.Status == LicenseStatus.Active);
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_HardwareFingerprintMismatch()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-002",
            ServerHardwareFingerprint = "hw-old-0001",
            ExpiresAt = DateTime.UtcNow.AddDays(10),
            Status = LicenseStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();

        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-002",
            HardwareFingerprint = "hw-new-0002",
            IdempotencyKey = "lic-2"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_SERVER_MISMATCH");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_HardwareFingerprintIsEmpty()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-003",
            HardwareFingerprint = " ",
            IdempotencyKey = "lic-3"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SERVER_HARDWARE_FINGERPRINT_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_HardwareFingerprintFormatInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-004",
            HardwareFingerprint = "fingerprint invalid",
            IdempotencyKey = "lic-4"
        };

        var result = await ExecuteWithTransactionAsync(context, handler, command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("SERVER_HARDWARE_FINGERPRINT_INVALID");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_LicenseIsRevoked()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Licenses.AddAsync(new License
        {
            LicenseKey = "LIC-005",
            ServerHardwareFingerprint = "hw-revoked-001",
            ExpiresAt = DateTime.UtcNow.AddDays(10),
            Status = LicenseStatus.Revoked,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-005",
            HardwareFingerprint = "hw-revoked-001",
            IdempotencyKey = "lic-revoked"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_REVOKED");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_LicenseKeyIsEmpty()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = " ",
            HardwareFingerprint = "hw-lic-required",
            IdempotencyKey = "lic-required"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_KEY_REQUIRED");
    }

    [Test]
    public async Task Should_UpdateLicense_When_ActiveAndFingerprintMatches()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var existing = new License
        {
            LicenseKey = "LIC-UPDATE-001",
            ServerHardwareFingerprint = "hw-update",
            ActivatedAt = DateTime.UtcNow.AddDays(-10),
            ExpiresAt = DateTime.UtcNow.AddDays(10),
            Status = LicenseStatus.Active,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            CreatedBy = "seed"
        };
        await context.Licenses.AddAsync(existing);
        await context.SaveChangesAsync();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context));

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-UPDATE-001",
            HardwareFingerprint = "hw-update",
            IdempotencyKey = "lic-update"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.Licenses.Should().ContainSingle(x => x.LicenseKey == "LIC-UPDATE-001" && x.Status == LicenseStatus.Active);
    }

    [Test]
    public async Task Should_MarkCache_When_ActivationSucceededWithCacheService()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        Mock<ILicenseQueryCache> licenseQueryCache = new();
        var handler = new ActivateLicenseCommandHandler(context, new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context), licenseQueryCache.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-CACHE-001",
            HardwareFingerprint = "hw-lic-cache",
            IdempotencyKey = "lic-cache"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        licenseQueryCache.Verify(x => x.MarkExistingAsync(It.IsAny<global::Insight.Application.Models.LicenseSummary>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static async Task<IResult<LicenseActivationResult>> ExecuteWithTransactionAsync(AppDbContext context, ActivateLicenseCommandHandler handler, ActivateLicenseCommand command, CancellationToken cancellationToken)
    {
        var logger = new Mock<ILogger<TransactionBehavior<ActivateLicenseCommand, IResult<LicenseActivationResult>>>>();
        var transactionManager = new TransactionManager(context);
        var behavior = new TransactionBehavior<ActivateLicenseCommand, IResult<LicenseActivationResult>>(
            logger.Object,
            transactionManager);
        return await behavior.Handle(command, () => handler.HandleAsync(command, cancellationToken), cancellationToken);
    }
}
