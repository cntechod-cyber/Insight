using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Web.Services.Alerting;
using Insight.Web.Services.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class OperationalAlertingWorkerTests
{
    [Test]
    public async Task Should_LogWarning_When_ReadinessFailureRateExceeded()
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("alerting-readiness-db"));
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
        Mock<ILogger<OperationalAlertingWorker>> logger = new();
        AlertingOptions alertingOptions = new()
        {
            Enabled = true,
            Rules = new AlertingRuleOptions
            {
                HealthReady5xxRateThreshold = 0.5,
                MinSampleCount = 2,
                SampleWindowSize = 5
            }
        };
        AuditMessageQueueOptions queueOptions = new()
        {
            Provider = "Memory"
        };
        TestHealthCheckService healthCheckService = new(HealthCheckResult.Unhealthy("failed"));
        OperationalAlertingWorker worker = new(
            Options.Create(alertingOptions),
            Options.Create(queueOptions),
            healthCheckService,
            scopeFactory,
            logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);

        VerifyWarningLogged(logger, "alert event triggered. alert_id=readiness.unhealthy_rate");
        VerifyWarningLogged(logger, "details_json={\"samples\":");
    }

    [Test]
    public async Task Should_LogWarning_When_RabbitMqFailureRateExceeded()
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("alerting-rabbitmq-db"));
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
        using (IServiceScope setupScope = serviceProvider.CreateScope())
        {
            AppDbContext dbContext = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
            dbContext.AuditLogOutboxes.AddRange(
                new AuditLogOutbox
                {
                    EventType = "evt-1",
                    Payload = "{}",
                    Status = OutboxStatus.Completed,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new AuditLogOutbox
                {
                    EventType = "evt-2",
                    Payload = "{}",
                    Status = OutboxStatus.Failed,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new AuditLogOutbox
                {
                    EventType = "evt-3",
                    Payload = "{}",
                    Status = OutboxStatus.DeadLetter,
                    CreatedAtUtc = DateTime.UtcNow
                });
            await dbContext.SaveChangesAsync();
        }

        Mock<ILogger<OperationalAlertingWorker>> logger = new();
        AlertingOptions alertingOptions = new()
        {
            Enabled = true,
            Rules = new AlertingRuleOptions
            {
                HealthReady5xxRateThreshold = 1.0,
                RabbitMqPublishFailureRateThreshold = 0.5,
                MinSampleCount = 3,
                RabbitMqLookbackMinutes = 10
            }
        };
        AuditMessageQueueOptions queueOptions = new()
        {
            Provider = "RabbitMQ"
        };
        TestHealthCheckService healthCheckService = new(HealthCheckResult.Healthy("ok"));
        OperationalAlertingWorker worker = new(
            Options.Create(alertingOptions),
            Options.Create(queueOptions),
            healthCheckService,
            scopeFactory,
            logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        VerifyWarningLogged(logger, "alert event triggered. alert_id=rabbitmq.publish_failure_rate");
        VerifyWarningLogged(logger, "details_json={\"total\":");
    }

    [Test]
    public async Task Should_SuppressDuplicateAlert_When_WithinSuppressionWindow()
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("alerting-suppression-db"));
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
        Mock<ILogger<OperationalAlertingWorker>> logger = new();
        AlertingOptions alertingOptions = new()
        {
            Enabled = true,
            SuppressionWindowSeconds = 3600,
            Rules = new AlertingRuleOptions
            {
                HealthReady5xxRateThreshold = 0.5,
                MinSampleCount = 1,
                SampleWindowSize = 5
            }
        };
        AuditMessageQueueOptions queueOptions = new()
        {
            Provider = "Memory"
        };
        TestHealthCheckService healthCheckService = new(HealthCheckResult.Unhealthy("failed"));
        OperationalAlertingWorker worker = new(
            Options.Create(alertingOptions),
            Options.Create(queueOptions),
            healthCheckService,
            scopeFactory,
            logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((value, _) => value.ToString()!.Contains("alert event triggered. alert_id=readiness.unhealthy_rate", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((value, _) =>
                    value.ToString()!.Contains("alert event suppressed. alert_id=readiness.unhealthy_rate", StringComparison.OrdinalIgnoreCase)
                    && value.ToString()!.Contains("details_json={\"elapsedSeconds\":", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public async Task Should_DoNothing_When_AlertingDisabled()
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase("alerting-disabled-db"));
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        IServiceScopeFactory scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
        Mock<ILogger<OperationalAlertingWorker>> logger = new();
        AlertingOptions alertingOptions = new()
        {
            Enabled = false
        };
        AuditMessageQueueOptions queueOptions = new()
        {
            Provider = "RabbitMQ"
        };
        TestHealthCheckService healthCheckService = new(HealthCheckResult.Unhealthy("failed"));
        OperationalAlertingWorker worker = new(
            Options.Create(alertingOptions),
            Options.Create(queueOptions),
            healthCheckService,
            scopeFactory,
            logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    private static void VerifyWarningLogged(Mock<ILogger<OperationalAlertingWorker>> logger, string expectedMessagePart)
    {
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((value, _) => value.ToString()!.Contains(expectedMessagePart, StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}
