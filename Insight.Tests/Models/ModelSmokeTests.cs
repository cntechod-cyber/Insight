using FluentAssertions;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Models.ValueObjects;
using NUnit.Framework;
using License = Insight.Models.Entities.License;

namespace Insight.Tests.Models;

[TestFixture]
public class ModelSmokeTests
{
    [Test]
    public void Should_SetAndReadBaseEntityProperties_When_AssigningValues()
    {
        var entity = new ModelSmokeTestEntity
        {
            Id = 7,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedBy = "creator",
            UpdatedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            UpdatedBy = "updater",
            IsDeleted = true,
            DeletedAt = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc)
        };

        entity.Id.Should().Be(7);
        entity.CreatedBy.Should().Be("creator");
        entity.UpdatedBy.Should().Be("updater");
        entity.IsDeleted.Should().BeTrue();
        entity.DeletedAt.Should().NotBeNull();
    }

    [Test]
    public void Should_UseExpectedDefaults_ForEntityFields()
    {
        var license = new License();
        var profile = new HardwareProfile();
        var record = new IdempotencyRecord();
        var outbox = new AuditLogOutbox();
        var security = new SecurityAuditLog();

        license.LicenseKey.Should().BeEmpty();
        license.Status.Should().Be(LicenseStatus.Pending);
        profile.Fingerprint.Should().BeEmpty();
        profile.MachineName.Should().BeEmpty();
        record.RequestKey.Should().BeEmpty();
        record.ResponsePayload.Should().BeEmpty();
        outbox.EventType.Should().BeEmpty();
        outbox.Payload.Should().BeEmpty();
        outbox.Status.Should().Be(OutboxStatus.Pending);
        security.EventType.Should().BeEmpty();
        security.Payload.Should().BeEmpty();
        security.PayloadHash.Should().BeEmpty();
        security.PreviousChainHash.Should().BeEmpty();
        security.ChainHash.Should().BeEmpty();
        security.Signature.Should().BeEmpty();
        security.SignatureAlgorithm.Should().Be("SHA256");
    }

    [Test]
    public void Should_HoldAssignedValues_ForDomainEntities()
    {
        var expiresAt = DateTime.UtcNow.AddDays(30);
        var lastSeen = DateTime.UtcNow;
        var activatedAt = DateTime.UtcNow.AddDays(-1);
        var outbox = new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            CreatedAtUtc = DateTime.UtcNow,
            ProcessedAtUtc = DateTime.UtcNow,
            Status = OutboxStatus.DeadLetter,
            RetryCount = 3,
            LastError = "error"
        };
        var license = new License
        {
            LicenseKey = "k1",
            ServerHardwareFingerprint = "fp1",
            ActivatedAt = activatedAt,
            ExpiresAt = expiresAt,
            Status = LicenseStatus.Active
        };
        var profile = new HardwareProfile
        {
            Fingerprint = "fp2",
            MachineName = "host",
            LastSeenAtUtc = lastSeen
        };
        var record = new IdempotencyRecord
        {
            RequestKey = "req",
            StatusCode = 200,
            ResponsePayload = "{}",
            ExpiresAtUtc = DateTime.UtcNow
        };
        var security = new SecurityAuditLog
        {
            OutboxId = 9,
            EventType = "evt",
            Payload = "{}",
            LoggedAtUtc = DateTime.UtcNow,
            PayloadHash = "a1",
            PreviousChainHash = "b1",
            ChainHash = "c1",
            Signature = "d1",
            SignatureAlgorithm = "SHA256"
        };

        outbox.Status.Should().Be(OutboxStatus.DeadLetter);
        outbox.RetryCount.Should().Be(3);
        license.Status.Should().Be(LicenseStatus.Active);
        license.ServerHardwareFingerprint.Should().Be("fp1");
        profile.MachineName.Should().Be("host");
        record.StatusCode.Should().Be(200);
        security.OutboxId.Should().Be(9);
        security.ChainHash.Should().Be("c1");
    }

    [Test]
    public void Should_ValidateIdentity_When_FieldsAreValid()
    {
        var identity = new Identity(1, "n", "e@x.com");
        identity.IsValid().Should().BeTrue();
    }

    [Test]
    public void Should_InvalidateIdentity_When_FieldsAreInvalid()
    {
        new Identity(0, "n", "e@x.com").IsValid().Should().BeFalse();
        new Identity(1, "", "e@x.com").IsValid().Should().BeFalse();
        new Identity(1, "n", "").IsValid().Should().BeFalse();
    }

    [Test]
    public void Should_MatchExpectedEnumValues()
    {
        ((int)LicenseStatus.Pending).Should().Be(0);
        ((int)LicenseStatus.Active).Should().Be(1);
        ((int)LicenseStatus.Expired).Should().Be(2);
        ((int)LicenseStatus.Revoked).Should().Be(3);
        ((int)OutboxStatus.Pending).Should().Be(0);
        ((int)OutboxStatus.Processing).Should().Be(1);
        ((int)OutboxStatus.Completed).Should().Be(2);
        ((int)OutboxStatus.Failed).Should().Be(3);
        ((int)OutboxStatus.DeadLetter).Should().Be(4);
    }
}
