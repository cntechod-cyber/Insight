using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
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
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-lic-001" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-001",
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

        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-new-0002" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-002",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = " " });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-003",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "fingerprint invalid" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);
        var command = new ActivateLicenseCommand
        {
            LicenseKey = "LIC-004",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-revoked-001" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-005",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-lic-required" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = " ",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-update" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-UPDATE-001",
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
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-lic-cache" });
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            licenseQueryCache.Object,
            detector.Object);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-CACHE-001",
            IdempotencyKey = "lic-cache"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        licenseQueryCache.Verify(x => x.MarkExistingAsync(It.IsAny<global::Insight.Application.Models.LicenseSummary>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_CertificateLicenseKeyMismatch()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-cert-001" });
        using RSA rsa = RSA.Create(2048);
        string publicKeyPem = rsa.ExportRSAPublicKeyPem();
        string certificatePayload = JsonSerializer.Serialize(new
        {
            licenseKey = "LIC-OTHER",
            expiresAtUtc = DateTime.UtcNow.AddDays(5),
            modules = "auth,permission",
            features = "export",
            maxNodes = 10
        });
        byte[] signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(certificatePayload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        string certificateSignature = Convert.ToBase64String(signatureBytes);
        var certificateOptions = Options.Create(new global::Insight.Infrastructure.Options.LicenseCertificateOptions
        {
            Enabled = true,
            RequireSignedCertificate = true,
            PublicKeyPem = publicKeyPem
        });
        var verifier = new global::Insight.Infrastructure.Services.Security.RsaLicenseCertificateVerifier(certificateOptions);
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object,
            verifier,
            certificateOptions);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-CERT-MISMATCH",
            IdempotencyKey = "lic-cert-mismatch",
            CertificatePayload = certificatePayload,
            CertificateSignature = certificateSignature
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_CERTIFICATE_KEY_MISMATCH");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_MaxNodesExceeded()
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
            LicenseKey = "LIC-EXISTING-001",
            Status = LicenseStatus.Active,
            ServerHardwareFingerprint = "hw-existing",
            ExpiresAt = DateTime.UtcNow.AddDays(5),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-new-node" });
        using RSA rsa = RSA.Create(2048);
        string publicKeyPem = rsa.ExportRSAPublicKeyPem();
        string certificatePayload = JsonSerializer.Serialize(new
        {
            licenseKey = "LIC-MAX-NODE",
            expiresAtUtc = DateTime.UtcNow.AddDays(5),
            modules = "users",
            features = "users.read",
            maxNodes = 1
        });
        byte[] signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(certificatePayload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        string certificateSignature = Convert.ToBase64String(signatureBytes);
        var certificateOptions = Options.Create(new global::Insight.Infrastructure.Options.LicenseCertificateOptions
        {
            Enabled = true,
            RequireSignedCertificate = true,
            PublicKeyPem = publicKeyPem
        });
        var verifier = new global::Insight.Infrastructure.Services.Security.RsaLicenseCertificateVerifier(certificateOptions);
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object,
            verifier,
            certificateOptions);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-MAX-NODE",
            IdempotencyKey = "lic-max-node",
            CertificatePayload = certificatePayload,
            CertificateSignature = certificateSignature
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_MAX_NODES_EXCEEDED");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_MaxDailyRequestsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        Mock<IServerHardwareDetector> detector = new();
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareSnapshot { Fingerprint = "hw-daily-001" });
        using RSA rsa = RSA.Create(2048);
        string publicKeyPem = rsa.ExportRSAPublicKeyPem();
        string certificatePayload = JsonSerializer.Serialize(new
        {
            licenseKey = "LIC-DAILY-INVALID",
            expiresAtUtc = DateTime.UtcNow.AddDays(5),
            modules = "users",
            features = "users.read",
            maxDailyRequests = 0
        });
        byte[] signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(certificatePayload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        string certificateSignature = Convert.ToBase64String(signatureBytes);
        var certificateOptions = Options.Create(new global::Insight.Infrastructure.Options.LicenseCertificateOptions
        {
            Enabled = true,
            RequireSignedCertificate = true,
            PublicKeyPem = publicKeyPem
        });
        var verifier = new global::Insight.Infrastructure.Services.Security.RsaLicenseCertificateVerifier(certificateOptions);
        var handler = new ActivateLicenseCommandHandler(
            context,
            new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context),
            null,
            detector.Object,
            verifier,
            certificateOptions);

        var result = await ExecuteWithTransactionAsync(context, handler, new ActivateLicenseCommand
        {
            LicenseKey = "LIC-DAILY-INVALID",
            IdempotencyKey = "lic-daily-invalid",
            CertificatePayload = certificatePayload,
            CertificateSignature = certificateSignature
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_MAX_DAILY_REQUESTS_INVALID");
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
