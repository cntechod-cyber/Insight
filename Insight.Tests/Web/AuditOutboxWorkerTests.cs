using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Events.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class AuditOutboxWorkerTests
{
    [Test]
    public async Task Should_ProcessPendingOutbox_When_ExecuteOnceCalled()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.Configure<AuditOutboxOptions>(x =>
        {
            x.BatchSize = 1;
            x.PollIntervalSeconds = 1;
            x.MaxRetryCount = 3;
        });
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<AuditOutboxPublishedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        services.AddSingleton(publisher.Object);
        services.AddScoped<AuditOutboxProcessor>();
        var provider = services.BuildServiceProvider();

        using (IServiceScope setupScope = provider.CreateScope())
        {
            var context = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.EnsureCreatedAsync();
            context.AuditLogOutboxes.Add(new AuditLogOutbox
            {
                EventType = "evt",
                Payload = "{}",
                Status = OutboxStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var worker = new AuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            provider.GetRequiredService<IOptions<AuditOutboxOptions>>());

        await worker.ExecuteOnceAsync(CancellationToken.None);

        using IServiceScope assertScope = provider.CreateScope();
        var assertContext = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await assertContext.AuditLogOutboxes.SingleAsync()).Status.Should().Be(OutboxStatus.Completed);
    }

    /// <summary>
    /// 测试恢复执行器会触发真实的 Outbox 工作者恢复动作并验证处理器可解析。
    /// </summary>
    [Test]
    public async Task Should_RunRealRecoveryAction_When_RecoveryRequested()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.Configure<AuditOutboxOptions>(x =>
        {
            x.BatchSize = 1;
            x.PollIntervalSeconds = 1;
            x.MaxRetryCount = 3;
        });
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddSingleton(Mock.Of<IEventPublisher>());
        services.AddScoped<AuditOutboxProcessor>();
        using ServiceProvider provider = services.BuildServiceProvider();
        using (IServiceScope setupScope = provider.CreateScope())
        {
            await setupScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
        }

        InMemoryComponentRecoveryRegistry recoveryRegistry = new();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        AuditOutboxWorker worker = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            provider.GetRequiredService<IOptions<AuditOutboxOptions>>(),
            null,
            null,
            recoveryRegistry);
        ComponentRecoveryExecutor executor = new(recoveryRegistry);

        ComponentRecoveryResult? result = await executor.TryRecoverAsync("AuditOutboxWorker", CancellationToken.None);

        result.Should().NotBeNull();
        result!.Succeeded.Should().BeTrue();
        result.Verified.Should().BeTrue();
        result.Detail.Should().Contain("processor resolved");
    }

    [Test]
    public void Should_ThrowException_When_ScopeFactoryIsNull()
    {
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var options = Options.Create(new AuditOutboxOptions());
        var action = () => new AuditOutboxWorker(null!, logger.Object, options);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_LoggerIsNull()
    {
        var options = Options.Create(new AuditOutboxOptions());
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var action = () => new AuditOutboxWorker(scopeFactory, null!, options);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_OptionsIsNull()
    {
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var action = () => new AuditOutboxWorker(scopeFactory, logger.Object, null!);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public async Task Should_ExitImmediately_When_CancellationAlreadyRequested()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var options = Options.Create(new AuditOutboxOptions());
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            options);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await worker.RunExecuteAsync(cts.Token);
    }

    [Test]
    public async Task Should_BreakLoop_When_OperationCanceledDuringExecution()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var options = Options.Create(new AuditOutboxOptions());
        using var cts = new CancellationTokenSource();
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            options,
            _ =>
            {
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            },
            _ => Task.CompletedTask);

        await worker.RunExecuteAsync(cts.Token);
    }

    [Test]
    public async Task Should_ContinueAfterError_AndStopWhen_DelayCancelsToken()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var options = Options.Create(new AuditOutboxOptions());
        using var cts = new CancellationTokenSource();
        var executeCount = 0;
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            options,
            _ =>
            {
                executeCount++;
                throw new InvalidOperationException("failed");
            },
            _ =>
            {
                cts.Cancel();
                return Task.CompletedTask;
            });

        await worker.RunExecuteAsync(cts.Token);

        executeCount.Should().Be(1);
    }

    [Test]
    public async Task Should_UseConfiguredPollInterval_When_DelayRuns()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            Options.Create(new AuditOutboxOptions { PollIntervalSeconds = 1 }));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var action = async () => await worker.RunDelayAsync(cts.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public async Task Should_FallbackPollInterval_When_ConfigIsInvalid()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            Options.Create(new AuditOutboxOptions { PollIntervalSeconds = 0 }));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var action = async () => await worker.RunDelayAsync(cts.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public async Task Should_BreakLoop_When_OperationCanceledDuringDelay()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var logger = new Mock<ILogger<AuditOutboxWorker>>();
        var options = Options.Create(new AuditOutboxOptions());
        using var cts = new CancellationTokenSource();
        var worker = new TestableAuditOutboxWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger.Object,
            options,
            _ =>
            {
                cts.Cancel();
                return Task.CompletedTask;
            },
            _ => throw new OperationCanceledException(cts.Token));

        await worker.RunExecuteAsync(cts.Token);
    }
}


