using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;
using Insight.Shared.Time.Implementations;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 审计 Outbox 消息分发后台服务测试。
/// </summary>
[TestFixture]
public class AuditOutboxMessageDispatchWorkerTests
{
    /// <summary>
    /// 测试消息分发时会写日志并上报运行时健康信息。
    /// </summary>
    [Test]
    public async Task Should_LogMessageAndRegisterRecovery_When_Dispatched()
    {
        Mock<IAuditOutboxMessageConsumer> consumer = new();
        consumer.Setup(x => x.ConsumeAsync(It.IsAny<CancellationToken>()))
            .Returns(GetMessages());
        Mock<ILogger<AuditOutboxMessageDispatchWorker>> logger = new();
        FrozenTimeProvider timeProvider = new();
        timeProvider.Freeze(new DateTime(2026, 3, 17, 2, 0, 0, DateTimeKind.Utc));
        InMemoryRuntimeComponentHealthRegistry runtimeRegistry = new();
        InMemoryComponentRecoveryRegistry recoveryRegistry = new();
        AuditOutboxMessageDispatchWorker worker = new(consumer.Object, logger.Object, runtimeRegistry, recoveryRegistry, timeProvider);
        var method = typeof(AuditOutboxMessageDispatchWorker).GetMethod("ExecuteAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        Task task = (Task)method!.Invoke(worker, new object[] { CancellationToken.None })!;
        await task;

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Audit outbox message dispatched")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        runtimeRegistry.GetSnapshots().Should().ContainSingle(item => item.ComponentName == "AuditOutboxMessageDispatchWorker");
        recoveryRegistry.Get("AuditOutboxMessageDispatchWorker").Should().NotBeNull();
    }

    /// <summary>
    /// 构造一条测试消息流。
    /// </summary>
    /// <returns>测试消息流。</returns>
    /// <summary>
    /// 测试恢复执行器会触发真实的消息分发恢复动作并验证消费者迭代器可重建。
    /// </summary>
    [Test]
    public async Task Should_RunRealRecoveryAction_When_DispatchWorkerRecoveryRequested()
    {
        Mock<IAuditOutboxMessageConsumer> consumer = new();
        consumer.Setup(x => x.ConsumeAsync(It.IsAny<CancellationToken>()))
            .Returns(GetMessages());
        Mock<ILogger<AuditOutboxMessageDispatchWorker>> logger = new();
        InMemoryComponentRecoveryRegistry recoveryRegistry = new();
        AuditOutboxMessageDispatchWorker worker = new(consumer.Object, logger.Object, null, recoveryRegistry, null);
        ComponentRecoveryExecutor executor = new(recoveryRegistry);

        ComponentRecoveryResult? result = await executor.TryRecoverAsync("AuditOutboxMessageDispatchWorker", CancellationToken.None);

        result.Should().NotBeNull();
        result!.Succeeded.Should().BeTrue();
        result.Verified.Should().BeTrue();
        result.Detail.Should().Contain("consumer loop restart");
    }

    private static async IAsyncEnumerable<AuditOutboxMessage> GetMessages()
    {
        yield return new AuditOutboxMessage(1, "evt", "{}", DateTime.UtcNow);
        await Task.CompletedTask;
    }
}
