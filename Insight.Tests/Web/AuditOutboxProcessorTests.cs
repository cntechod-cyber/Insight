using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Events.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class AuditOutboxProcessorTests
{
    [Test]
    public async Task Should_CompleteOutboxAndWriteSecurityLog_When_ProcessSucceeds()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(1);
        var outbox = await context.AuditLogOutboxes.SingleAsync();
        outbox.Status.Should().Be(OutboxStatus.Completed);
        outbox.ProcessedAtUtc.Should().NotBeNull();
        var securityLog = await context.SecurityAuditLogs.SingleAsync();
        securityLog.PayloadHash.Should().NotBeNullOrWhiteSpace();
        securityLog.ChainHash.Should().NotBeNullOrWhiteSpace();
        securityLog.Signature.Should().NotBeNullOrWhiteSpace();
        securityLog.SignatureAlgorithm.Should().Be("SHA256");
        (await context.SecurityAuditLogs.CountAsync()).Should().Be(1);
        publisher.Verify(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_PublishAuditMessage_When_MessagePublisherRegistered()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var eventPublisher = new Mock<IEventPublisher>();
        eventPublisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var messagePublisher = new Mock<IAuditOutboxMessagePublisher>();
        messagePublisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            eventPublisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }),
            messagePublisher.Object);

        int count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(1);
        messagePublisher.Verify(x => x.PublishAsync(It.IsAny<AuditOutboxMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_LinkChainHashAcrossLogs_When_ProcessingMultipleOutboxes()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt-1",
            Payload = "{\"k\":1}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt-2",
            Payload = "{\"k\":2}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(2);
        var logs = await context.SecurityAuditLogs.OrderBy(x => x.Id).ToListAsync();
        logs.Should().HaveCount(2);
        logs[0].PreviousChainHash.Should().BeEmpty();
        logs[0].ChainHash.Should().NotBeNullOrWhiteSpace();
        logs[1].PreviousChainHash.Should().Be(logs[0].ChainHash);
        logs[1].ChainHash.Should().NotBeNullOrWhiteSpace();
        logs[0].Signature.Should().NotBeNullOrWhiteSpace();
        logs[1].Signature.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task Should_MarkOutboxFailedAndIncreaseRetry_When_PublishThrows()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish failed"));
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(0);
        var outbox = await context.AuditLogOutboxes.SingleAsync();
        outbox.Status.Should().Be(OutboxStatus.Failed);
        outbox.RetryCount.Should().Be(1);
        outbox.LastError.Should().Contain("publish failed");
        (await context.SecurityAuditLogs.CountAsync()).Should().Be(1);
    }

    [Test]
    public async Task Should_NotDuplicateSecurityLog_When_RetryingFailedOutbox()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var outbox = new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Failed,
            RetryCount = 1,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.AuditLogOutboxes.Add(outbox);
        await context.SaveChangesAsync();
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = outbox.Id,
            EventType = outbox.EventType,
            Payload = outbox.Payload,
            LoggedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(1);
        (await context.SecurityAuditLogs.CountAsync()).Should().Be(1);
        (await context.AuditLogOutboxes.SingleAsync()).Status.Should().Be(OutboxStatus.Completed);
    }

    [Test]
    public async Task Should_MoveToDeadLetter_When_FailureReachesRetryThreshold()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            RetryCount = 2,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fatal"));
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(0);
        var outbox = await context.AuditLogOutboxes.SingleAsync();
        outbox.RetryCount.Should().Be(3);
        outbox.Status.Should().Be(OutboxStatus.DeadLetter);
    }

    [Test]
    public async Task Should_SkipFailedOutbox_When_RetryAlreadyAtThreshold()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Failed,
            RetryCount = 3,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(0);
        publisher.Verify(
            x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        (await context.AuditLogOutboxes.SingleAsync()).Status.Should().Be(OutboxStatus.Failed);
    }

    [Test]
    public async Task Should_ReturnZero_When_NoCandidateExists()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var publisher = new Mock<IEventPublisher>();
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(10, CancellationToken.None);

        count.Should().Be(0);
    }

    [Test]
    public async Task Should_ThrowException_When_BatchSizeIsNotPositive()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var publisher = new Mock<IEventPublisher>();
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 3 }));

        var action = async () => await processor.ProcessBatchAsync(0, CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Should_UseConfiguredBatchSize_When_CallingDefaultProcess()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt-1",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt-2",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 1, MaxRetryCount = 3 }));

        var count = await processor.ProcessBatchAsync(CancellationToken.None);

        count.Should().Be(1);
        (await context.AuditLogOutboxes.CountAsync(x => x.Status == OutboxStatus.Completed)).Should().Be(1);
        (await context.AuditLogOutboxes.CountAsync(x => x.Status == OutboxStatus.Pending)).Should().Be(1);
    }

    [Test]
    public async Task Should_FallbackMaxRetryToOne_When_ConfigIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("failed"));
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var processor = new AuditOutboxProcessor(
            context,
            publisher.Object,
            logger.Object,
            Options.Create(new AuditOutboxOptions { BatchSize = 100, MaxRetryCount = 0 }));

        await processor.ProcessBatchAsync(10, CancellationToken.None);

        (await context.AuditLogOutboxes.SingleAsync()).Status.Should().Be(OutboxStatus.DeadLetter);
    }

    [Test]
    public void Should_ThrowException_When_DbContextIsNull()
    {
        var publisher = new Mock<IEventPublisher>();
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var options = Options.Create(new AuditOutboxOptions());
        var action = () => new AuditOutboxProcessor(null!, publisher.Object, logger.Object, options);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_EventPublisherIsNull()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var context = new AppDbContext(dbOptions);
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var options = Options.Create(new AuditOutboxOptions());
        var action = () => new AuditOutboxProcessor(context, null!, logger.Object, options);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_LoggerIsNull()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var context = new AppDbContext(dbOptions);
        var publisher = new Mock<IEventPublisher>();
        var options = Options.Create(new AuditOutboxOptions());
        var action = () => new AuditOutboxProcessor(context, publisher.Object, null!, options);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_OptionsIsNull()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        using var context = new AppDbContext(dbOptions);
        var publisher = new Mock<IEventPublisher>();
        var logger = new Mock<ILogger<AuditOutboxProcessor>>();
        var action = () => new AuditOutboxProcessor(context, publisher.Object, logger.Object, null!);
        action.Should().Throw<ArgumentNullException>();
    }
}


