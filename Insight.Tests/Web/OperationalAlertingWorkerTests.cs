using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Web.Core.Observability;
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
    public async Task Should_SkipEvaluation_When_Disabled()
    {
        var alertingOptions = Options.Create(new AlertingOptions { Enabled = false });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "RabbitMQ" });
        var healthService = new Mock<HealthCheckService>();
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        healthService.Verify(x => x.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Should_LogReadinessAlert_When_UnhealthyRateHigh()
    {
        var alertingOptions = Options.Create(new AlertingOptions
        {
            Enabled = true,
            Rules = new AlertingRuleOptions
            {
                SampleWindowSize = 2,
                MinSampleCount = 2,
                HealthReady5xxRateThreshold = 0.5
            }
        });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "Memory" });
        var healthService = new Mock<HealthCheckService>();
        healthService.Setup(x => x.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Unhealthy));
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("readiness_unhealthy_rate")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task Should_LogRabbitMqAlert_When_FailureRateHigh()
    {
        using var dbContext = await CreateDbContextAsync();
        dbContext.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Completed,
            CreatedAtUtc = DateTime.UtcNow
        });
        dbContext.AuditLogOutboxes.Add(new AuditLogOutbox
        {
            EventType = "evt",
            Payload = "{}",
            Status = OutboxStatus.Failed,
            CreatedAtUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(_ => { });
        services.AddScoped(_ => dbContext);
        IServiceProvider provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
        var alertingOptions = Options.Create(new AlertingOptions
        {
            Enabled = true,
            Rules = new AlertingRuleOptions
            {
                MinSampleCount = 2,
                RabbitMqPublishFailureRateThreshold = 0.5,
                RabbitMqLookbackMinutes = 30
            }
        });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "RabbitMQ" });
        var healthService = new Mock<HealthCheckService>();
        healthService.Setup(x => x.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Healthy));
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("rabbitmq_publish_failure_rate")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task Should_SuppressRepeatedAlert_WithinWindow()
    {
        var alertingOptions = Options.Create(new AlertingOptions
        {
            Enabled = true,
            SuppressionWindowSeconds = 300,
            Rules = new AlertingRuleOptions
            {
                SampleWindowSize = 2,
                MinSampleCount = 2,
                HealthReady5xxRateThreshold = 0.5
            }
        });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "Memory" });
        var healthService = new Mock<HealthCheckService>();
        healthService.Setup(x => x.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Unhealthy));
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("suppressed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task Should_ExecuteAsyncLoop_When_Cancelled()
    {
        var alertingOptions = Options.Create(new AlertingOptions
        {
            Enabled = false,
            EvaluationIntervalSeconds = 1
        });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "Memory" });
        var healthService = new Mock<HealthCheckService>();
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object);
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(100);
        var method = typeof(OperationalAlertingWorker).GetMethod("ExecuteAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        var task = (Task)method!.Invoke(worker, new object[] { cts.Token })!;
        await task;
    }

    [Test]
    public async Task Should_ReportProtectionSignal_When_ReadinessAlertTriggered()
    {
        var alertingOptions = Options.Create(new AlertingOptions
        {
            Enabled = true,
            Rules = new AlertingRuleOptions
            {
                SampleWindowSize = 2,
                MinSampleCount = 2,
                HealthReady5xxRateThreshold = 0.5
            }
        });
        var queueOptions = Options.Create(new AuditMessageQueueOptions { Provider = "Memory" });
        var healthService = new Mock<HealthCheckService>();
        healthService.Setup(x => x.CheckHealthAsync(It.IsAny<Func<HealthCheckRegistration, bool>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateReport(HealthStatus.Unhealthy));
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var logger = new Mock<ILogger<OperationalAlertingWorker>>();
        var signalSink = new Mock<ISystemProtectionSignalSink>();
        signalSink
            .Setup(x => x.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "alert", 1, 1));
        var worker = new OperationalAlertingWorker(alertingOptions, queueOptions, healthService.Object, scopeFactory, logger.Object, null, signalSink.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            x => x.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "operational-alerting" && signal.Name == "readiness_unhealthy_rate"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static HealthReport CreateReport(HealthStatus status)
    {
        var entry = new HealthReportEntry(status, "check", TimeSpan.Zero, null, null, new[] { "ready" });
        return new HealthReport(new Dictionary<string, HealthReportEntry> { ["ready"] = entry }, TimeSpan.Zero);
    }

    private static async Task<AppDbContext> CreateDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("alerting-db-" + Guid.NewGuid().ToString("N"))
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }
}
