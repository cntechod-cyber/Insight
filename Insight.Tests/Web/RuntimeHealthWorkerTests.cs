using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Enums;
using Insight.Shared.Time.Implementations;
using Insight.Web.Core.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 运行时组件健康检测后台服务测试。
/// </summary>
[TestFixture]
public class RuntimeHealthWorkerTests
{
    /// <summary>
    /// 测试组件心跳超时会触发保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_HeartbeatStalled()
    {
        FrozenTimeProvider timeProvider = new();
        DateTime initialTime = new(2026, 3, 17, 0, 0, 0, DateTimeKind.Utc);
        timeProvider.Freeze(initialTime);
        InMemoryRuntimeComponentHealthRegistry registry = new();
        registry.ReportHeartbeat("AuditOutboxWorker", RuntimeComponentType.BackgroundWorker, initialTime, "started");
        InMemoryModuleProtectionStateStore moduleProtectionStateStore = new();
        InMemorySystemProtectionStateStore systemProtectionStateStore = new();
        InMemoryComponentRecoveryRegistry componentRecoveryRegistry = new();
        ComponentRecoveryExecutor componentRecoveryExecutor = new(componentRecoveryRegistry);
        InMemorySystemSecurityDetectionStore detectionStore = new();
        InMemoryRuntimeProtectionEventStore runtimeProtectionEventStore = new();
        Mock<ILogger<RuntimeHealthWorker>> logger = new();
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "runtime", 1, 1));
        RuntimeHealthWorker worker = new(
            Options.Create(new RuntimeHealthOptions
            {
                Enabled = true,
                HeartbeatStallThresholdSeconds = 60,
                ProgressStallThresholdSeconds = 120
            }),
            registry,
            moduleProtectionStateStore,
            systemProtectionStateStore,
            componentRecoveryExecutor,
            componentRecoveryRegistry,
            detectionStore,
            runtimeProtectionEventStore,
            logger.Object,
            timeProvider,
            signalSink.Object);
        timeProvider.Freeze(initialTime.AddMinutes(2));

        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "runtime-health" && signal.Name == "component_heartbeat_stalled"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        detectionStore.GetRecent(new SystemSecurityDetectionQueryCriteria(1, 10, "runtime-health", null, null), out _)
            .Should().Contain(item => item.SignalName == "component_heartbeat_stalled" && item.Target == "AuditOutboxWorker");
        runtimeProtectionEventStore.GetRecent(10)
            .Should().Contain(item => item.Kind == RuntimeProtectionEventKind.AnomalyDetected && item.ComponentName == "AuditOutboxWorker");
    }

    /// <summary>
    /// 测试存在积压且进度停滞时会触发保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_ProgressStalledWithBacklog()
    {
        FrozenTimeProvider timeProvider = new();
        DateTime initialTime = new(2026, 3, 17, 1, 0, 0, DateTimeKind.Utc);
        timeProvider.Freeze(initialTime);
        InMemoryRuntimeComponentHealthRegistry registry = new();
        registry.ReportProgress("IntrusionDetectionWorker", RuntimeComponentType.BackgroundWorker, 10, initialTime, 5, 20, "started");
        InMemoryModuleProtectionStateStore moduleProtectionStateStore = new();
        InMemorySystemProtectionStateStore systemProtectionStateStore = new();
        InMemoryComponentRecoveryRegistry componentRecoveryRegistry = new();
        ComponentRecoveryExecutor componentRecoveryExecutor = new(componentRecoveryRegistry);
        InMemorySystemSecurityDetectionStore detectionStore = new();
        InMemoryRuntimeProtectionEventStore runtimeProtectionEventStore = new();
        Mock<ILogger<RuntimeHealthWorker>> logger = new();
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "runtime", 1, 1));
        RuntimeHealthWorker worker = new(
            Options.Create(new RuntimeHealthOptions
            {
                Enabled = true,
                HeartbeatStallThresholdSeconds = 300,
                ProgressStallThresholdSeconds = 60,
                MinimumBacklogForProgressStall = 1
            }),
            registry,
            moduleProtectionStateStore,
            systemProtectionStateStore,
            componentRecoveryExecutor,
            componentRecoveryRegistry,
            detectionStore,
            runtimeProtectionEventStore,
            logger.Object,
            timeProvider,
            signalSink.Object);
        timeProvider.Freeze(initialTime.AddMinutes(2));

        await worker.ExecuteOnceAsync(CancellationToken.None);

        registry.GetSnapshots().Single(item => item.ComponentName == "IntrusionDetectionWorker").State.Should().Be(RuntimeComponentState.Stalled);
        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "runtime-health" && signal.Name == "component_progress_stalled"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// 测试组件恢复成功时会记录带恢复类型与验证结果的运行时事件。
    /// </summary>
    [Test]
    public async Task Should_RecordRecoveryDetail_When_ComponentRecovered()
    {
        FrozenTimeProvider timeProvider = new();
        DateTime initialTime = new(2026, 3, 17, 2, 0, 0, DateTimeKind.Utc);
        timeProvider.Freeze(initialTime);
        InMemoryRuntimeComponentHealthRegistry registry = new();
        registry.ReportHeartbeat("Module:UserManagement", RuntimeComponentType.Module, initialTime, "module started");
        InMemoryModuleProtectionStateStore moduleProtectionStateStore = new();
        InMemorySystemProtectionStateStore systemProtectionStateStore = new();
        InMemoryComponentRecoveryRegistry componentRecoveryRegistry = new();
        componentRecoveryRegistry.Register(new ComponentRecoveryRegistration(
            "Module:UserManagement",
            ComponentRecoveryKind.RestartWorker,
            "UserManagement",
            _ => Task.FromResult("module restarted"),
            _ => Task.FromResult(true)));
        ComponentRecoveryExecutor componentRecoveryExecutor = new(componentRecoveryRegistry);
        InMemorySystemSecurityDetectionStore detectionStore = new();
        InMemoryRuntimeProtectionEventStore runtimeProtectionEventStore = new();
        Mock<ILogger<RuntimeHealthWorker>> logger = new();
        RuntimeHealthWorker worker = new(
            Options.Create(new RuntimeHealthOptions
            {
                Enabled = true,
                HeartbeatStallThresholdSeconds = 60,
                ProgressStallThresholdSeconds = 300,
                DependencyFailureThreshold = 1
            }),
            registry,
            moduleProtectionStateStore,
            systemProtectionStateStore,
            componentRecoveryExecutor,
            componentRecoveryRegistry,
            detectionStore,
            runtimeProtectionEventStore,
            logger.Object,
            timeProvider,
            null);
        timeProvider.Freeze(initialTime.AddMinutes(2));

        await worker.ExecuteOnceAsync(CancellationToken.None);

        runtimeProtectionEventStore.GetRecent(10)
            .Should().Contain(item =>
                item.Kind == RuntimeProtectionEventKind.RecoverySucceeded
                && item.ComponentName == "Module:UserManagement"
                && item.Detail.Contains("kind=RestartWorker")
                && item.Detail.Contains("verified=True")
                && item.Detail.Contains("module restarted"));
    }
}
