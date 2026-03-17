using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Models.Enums;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 运行时组件健康检测后台服务。
/// </summary>
public sealed class RuntimeHealthWorker : BackgroundService
{
    /// <summary>
    /// 运行时健康配置。
    /// </summary>
    private readonly RuntimeHealthOptions _options;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry _runtimeComponentHealthRegistry;

    /// <summary>
    /// 模块保护状态存储接口。
    /// </summary>
    private readonly IModuleProtectionStateStore _moduleProtectionStateStore;

    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _systemProtectionStateStore;

    /// <summary>
    /// 组件恢复执行器。
    /// </summary>
    private readonly IComponentRecoveryExecutor _componentRecoveryExecutor;

    /// <summary>
    /// 组件恢复注册表。
    /// </summary>
    private readonly IComponentRecoveryRegistry _componentRecoveryRegistry;

    /// <summary>
    /// 系统安全检测事件存储接口。
    /// </summary>
    private readonly ISystemSecurityDetectionStore _detectionStore;

    /// <summary>
    /// 运行时保护事件存储接口。
    /// </summary>
    private readonly IRuntimeProtectionEventStore _runtimeProtectionEventStore;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<RuntimeHealthWorker> _logger;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 最近一次告警时间索引。
    /// </summary>
    private readonly Dictionary<string, DateTime> _lastAlertUtcById = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 内部状态同步锁。
    /// </summary>
    private readonly object _stateSyncRoot = new();

    /// <summary>
    /// 初始化运行时组件健康检测后台服务实例。
    /// </summary>
    /// <param name="options">运行时健康配置。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="moduleProtectionStateStore">模块保护状态存储接口。</param>
    /// <param name="systemProtectionStateStore">系统保护状态存储接口。</param>
    /// <param name="componentRecoveryExecutor">组件恢复执行器。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="detectionStore">系统安全检测事件存储接口。</param>
    /// <param name="runtimeProtectionEventStore">运行时保护事件存储接口。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public RuntimeHealthWorker(IOptions<RuntimeHealthOptions> options, IRuntimeComponentHealthRegistry runtimeComponentHealthRegistry, IModuleProtectionStateStore moduleProtectionStateStore, ISystemProtectionStateStore systemProtectionStateStore, IComponentRecoveryExecutor componentRecoveryExecutor, IComponentRecoveryRegistry componentRecoveryRegistry, ISystemSecurityDetectionStore detectionStore, IRuntimeProtectionEventStore runtimeProtectionEventStore, ILogger<RuntimeHealthWorker> logger, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry ?? throw new ArgumentNullException(nameof(runtimeComponentHealthRegistry));
        _moduleProtectionStateStore = moduleProtectionStateStore ?? throw new ArgumentNullException(nameof(moduleProtectionStateStore));
        _systemProtectionStateStore = systemProtectionStateStore ?? throw new ArgumentNullException(nameof(systemProtectionStateStore));
        _componentRecoveryExecutor = componentRecoveryExecutor ?? throw new ArgumentNullException(nameof(componentRecoveryExecutor));
        _componentRecoveryRegistry = componentRecoveryRegistry ?? throw new ArgumentNullException(nameof(componentRecoveryRegistry));
        _detectionStore = detectionStore ?? throw new ArgumentNullException(nameof(detectionStore));
        _runtimeProtectionEventStore = runtimeProtectionEventStore ?? throw new ArgumentNullException(nameof(runtimeProtectionEventStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
        _componentRecoveryRegistry.Register(new ComponentRecoveryRegistration(
            "RuntimeHealthWorker",
            ComponentRecoveryKind.RestartWorker,
            "Platform",
            ResetWorkerStateAsync,
            VerifyWorkerStateAsync));
    }

    /// <summary>
    /// 执行后台评估循环。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecuteOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "runtime health loop failed");
            }

            try
            {
                int intervalSeconds = _options.EvaluationIntervalSeconds > 0 ? _options.EvaluationIntervalSeconds : 30;
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    /// <summary>
    /// 执行一次运行时健康评估。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ExecuteOnceAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        DateTime utcNow = _timeProvider.UtcNow;
        IReadOnlyCollection<RuntimeComponentHealthSnapshot> snapshots = _runtimeComponentHealthRegistry.GetSnapshots();
        foreach (RuntimeComponentHealthSnapshot snapshot in snapshots)
        {
            bool heartbeatHealthy = utcNow - snapshot.LastHeartbeatUtc < TimeSpan.FromSeconds(_options.HeartbeatStallThresholdSeconds > 0 ? _options.HeartbeatStallThresholdSeconds : 120);
            bool progressHealthy = snapshot.LastProgressUtc == null
                || snapshot.Backlog.GetValueOrDefault() < (_options.MinimumBacklogForProgressStall > 0 ? _options.MinimumBacklogForProgressStall : 1)
                || utcNow - snapshot.LastProgressUtc.Value < TimeSpan.FromSeconds(_options.ProgressStallThresholdSeconds > 0 ? _options.ProgressStallThresholdSeconds : 180);
            bool dependencyHealthy = snapshot.ComponentType != RuntimeComponentType.ExternalDependency
                || snapshot.ConsecutiveFailures < (_options.DependencyFailureThreshold > 0 ? _options.DependencyFailureThreshold : 3);

            if (heartbeatHealthy && progressHealthy && dependencyHealthy)
            {
                _runtimeComponentHealthRegistry.UpdateState(snapshot.ComponentName, RuntimeComponentState.Healthy);
                TryRestoreProtection(snapshot);
                continue;
            }

            if (!heartbeatHealthy)
            {
                _runtimeComponentHealthRegistry.UpdateState(snapshot.ComponentName, RuntimeComponentState.Stalled);
                await HandleComponentAnomalyAsync(snapshot, "component_heartbeat_stalled", $"组件 {snapshot.ComponentName} 超过阈值未更新心跳。", cancellationToken);
                continue;
            }

            if (!progressHealthy)
            {
                _runtimeComponentHealthRegistry.UpdateState(snapshot.ComponentName, RuntimeComponentState.Stalled);
                await HandleComponentAnomalyAsync(snapshot, "component_progress_stalled", $"组件 {snapshot.ComponentName} 在存在积压时未推进进度。", cancellationToken);
                continue;
            }

            _runtimeComponentHealthRegistry.UpdateState(snapshot.ComponentName, RuntimeComponentState.Degraded);
            await HandleComponentAnomalyAsync(snapshot, "external_dependency_unhealthy", $"外部依赖 {snapshot.ComponentName} 连续失败次数过高。", cancellationToken);
        }
    }

    /// <summary>
    /// 处理组件异常。
    /// </summary>
    /// <param name="snapshot">组件健康快照。</param>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task HandleComponentAnomalyAsync(RuntimeComponentHealthSnapshot snapshot, string signalName, string reason, CancellationToken cancellationToken)
    {
        RecordDetection(signalName, reason, snapshot.ComponentName);
        RecordRuntimeEvent(RuntimeProtectionEventKind.AnomalyDetected, snapshot.ComponentName, ResolveModuleName(snapshot.ComponentName), $"{signalName}: {reason}");
        if (!TryLogAlert($"runtime-health:{signalName}:{snapshot.ComponentName}", signalName, reason))
        {
            return;
        }

        RecordRuntimeEvent(
            RuntimeProtectionEventKind.RecoveryAttempted,
            snapshot.ComponentName,
            ResolveModuleName(snapshot.ComponentName),
            $"attempting recovery for {signalName}");
        ComponentRecoveryResult? recoveryResult = await _componentRecoveryExecutor.TryRecoverAsync(snapshot.ComponentName, cancellationToken);
        if (recoveryResult is { Succeeded: true, Verified: true })
        {
            _runtimeComponentHealthRegistry.UpdateState(snapshot.ComponentName, RuntimeComponentState.Healthy);
            RecordDetection("component_recovered", recoveryResult.Detail, snapshot.ComponentName);
            RecordRuntimeEvent(
                RuntimeProtectionEventKind.RecoverySucceeded,
                snapshot.ComponentName,
                recoveryResult.ModuleName,
                $"kind={recoveryResult.RecoveryKind}; verified={recoveryResult.Verified}; detail={recoveryResult.Detail}");
            RestoreProtectionForRecovery(recoveryResult);
            return;
        }

        string recoveryFailureDetail = recoveryResult == null
            ? $"kind=Unknown; verified=false; detail=no recovery registration for {signalName}"
            : $"kind={recoveryResult.RecoveryKind}; verified={recoveryResult.Verified}; detail={recoveryResult.Detail}";
        RecordRuntimeEvent(
            RuntimeProtectionEventKind.RecoveryFailed,
            snapshot.ComponentName,
            ResolveModuleName(snapshot.ComponentName),
            recoveryFailureDetail);
        ComponentRecoveryRegistration? registration = _componentRecoveryRegistry.Get(snapshot.ComponentName);
        string moduleName = registration?.ModuleName ?? ResolveModuleName(snapshot.ComponentName);
        if (!string.IsNullOrWhiteSpace(moduleName) && !string.Equals(moduleName, "Platform", StringComparison.OrdinalIgnoreCase))
        {
            _moduleProtectionStateStore.SetMode(moduleName, ModuleProtectionMode.ReadOnlyDegraded, $"runtime-health:{signalName}:{snapshot.ComponentName}", _timeProvider.UtcNow, "runtime-health-worker");
            RecordRuntimeEvent(RuntimeProtectionEventKind.ModuleProtectionActivated, snapshot.ComponentName, moduleName, $"module entered read-only degraded because of {signalName}");
            return;
        }

        RecordRuntimeEvent(RuntimeProtectionEventKind.SystemProtectionEscalated, snapshot.ComponentName, moduleName, $"escalated to system protection because of {signalName}");
        await ReportProtectionSignalAsync(signalName, reason, snapshot.ComponentName, cancellationToken);
    }

    /// <summary>
    /// 在组件恢复健康时尝试退出保护状态。
    /// </summary>
    /// <param name="snapshot">组件健康快照。</param>
    private void TryRestoreProtection(RuntimeComponentHealthSnapshot snapshot)
    {
        ComponentRecoveryRegistration? registration = _componentRecoveryRegistry.Get(snapshot.ComponentName);
        string moduleName = registration?.ModuleName ?? ResolveModuleName(snapshot.ComponentName);
        if (!string.IsNullOrWhiteSpace(moduleName))
        {
            ModuleProtectionStateSnapshot moduleSnapshot = _moduleProtectionStateStore.GetCurrent(moduleName);
            if (moduleSnapshot.Mode != ModuleProtectionMode.Normal
                && moduleSnapshot.Reason.StartsWith("runtime-health:", StringComparison.OrdinalIgnoreCase))
            {
                _moduleProtectionStateStore.SetMode(moduleName, ModuleProtectionMode.Normal, $"auto-recovered:{snapshot.ComponentName}", _timeProvider.UtcNow, "runtime-health-worker");
                RecordRuntimeEvent(RuntimeProtectionEventKind.ModuleProtectionRestored, snapshot.ComponentName, moduleName, "module protection restored automatically");
            }
        }

        SystemProtectionStateSnapshot systemSnapshot = _systemProtectionStateStore.GetCurrent();
        if (systemSnapshot.Mode != SystemProtectionMode.Normal
            && systemSnapshot.Reason.StartsWith("auto-protection:runtime-health:", StringComparison.OrdinalIgnoreCase))
        {
            _systemProtectionStateStore.SetMode(SystemProtectionMode.Normal, $"auto-recovered:{snapshot.ComponentName}", _timeProvider.UtcNow, "runtime-health-worker");
            RecordRuntimeEvent(RuntimeProtectionEventKind.SystemProtectionRestored, snapshot.ComponentName, moduleName, "system protection restored automatically");
        }
    }

    /// <summary>
    /// 根据恢复结果恢复保护状态。
    /// </summary>
    /// <param name="recoveryResult">恢复结果。</param>
    private void RestoreProtectionForRecovery(ComponentRecoveryResult recoveryResult)
    {
        if (!string.IsNullOrWhiteSpace(recoveryResult.ModuleName) && !string.Equals(recoveryResult.ModuleName, "Platform", StringComparison.OrdinalIgnoreCase))
        {
            _moduleProtectionStateStore.SetMode(recoveryResult.ModuleName, ModuleProtectionMode.Normal, $"component-recovered:{recoveryResult.ComponentName}", _timeProvider.UtcNow, "runtime-health-worker");
            RecordRuntimeEvent(RuntimeProtectionEventKind.ModuleProtectionRestored, recoveryResult.ComponentName, recoveryResult.ModuleName, "module protection restored after successful recovery");
            return;
        }

        SystemProtectionStateSnapshot systemSnapshot = _systemProtectionStateStore.GetCurrent();
        if (systemSnapshot.Mode != SystemProtectionMode.Normal
            && systemSnapshot.Reason.StartsWith("auto-protection:runtime-health:", StringComparison.OrdinalIgnoreCase))
        {
            _systemProtectionStateStore.SetMode(SystemProtectionMode.Normal, $"component-recovered:{recoveryResult.ComponentName}", _timeProvider.UtcNow, "runtime-health-worker");
            RecordRuntimeEvent(RuntimeProtectionEventKind.SystemProtectionRestored, recoveryResult.ComponentName, recoveryResult.ModuleName, "system protection restored after successful recovery");
        }
    }

    /// <summary>
    /// 记录系统安全检测事件。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="target">目标标识。</param>
    private void RecordDetection(string signalName, string reason, string target)
    {
        _detectionStore.Record(new SystemSecurityDetectionEntry(
            "runtime-health",
            signalName,
            reason,
            target,
            false,
            null,
            _timeProvider.UtcNow));
    }

    /// <summary>
    /// 记录运行时保护事件。
    /// </summary>
    /// <param name="kind">事件类型。</param>
    /// <param name="componentName">组件名称。</param>
    /// <param name="moduleName">模块名称。</param>
    /// <param name="detail">事件明细。</param>
    private void RecordRuntimeEvent(RuntimeProtectionEventKind kind, string componentName, string? moduleName, string detail)
    {
        _runtimeProtectionEventStore.Record(new RuntimeProtectionEventEntry(
            kind,
            componentName,
            string.IsNullOrWhiteSpace(moduleName) ? null : moduleName,
            detail,
            _timeProvider.UtcNow));
    }

    /// <summary>
    /// 记录运行时健康告警并判断是否需要触发。
    /// </summary>
    /// <param name="alertId">告警标识。</param>
    /// <param name="ruleName">规则名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <returns>是否需要继续触发后续动作。</returns>
    private bool TryLogAlert(string alertId, string ruleName, string reason)
    {
        DateTime utcNow = _timeProvider.UtcNow;
        int suppressionWindowSeconds = _options.SuppressionWindowSeconds > 0 ? _options.SuppressionWindowSeconds : 300;
        if (_lastAlertUtcById.TryGetValue(alertId, out DateTime lastAlertUtc)
            && utcNow - lastAlertUtc < TimeSpan.FromSeconds(suppressionWindowSeconds))
        {
            return false;
        }

        _lastAlertUtcById[alertId] = utcNow;
        _logger.LogWarning(
            "runtime health alert triggered. alert_id={AlertId}, rule={RuleName}, reason={Reason}",
            alertId,
            ruleName,
            reason);
        return true;
    }

    /// <summary>
    /// 上报全局保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="target">目标标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, string target, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "runtime-health",
                signalName,
                $"{reason} target={target}",
                SystemProtectionMode.ReadOnlyDegraded,
                1,
                _timeProvider.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// 解析组件所属模块名称。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <returns>模块名称。</returns>
    private static string ResolveModuleName(string componentName)
    {
        if (componentName.StartsWith("Module:", StringComparison.OrdinalIgnoreCase))
        {
            return componentName["Module:".Length..];
        }

        return string.Empty;
    }

    /// <summary>
    /// 重置运行时健康评估器内部状态。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置结果描述。</returns>
    private Task<string> ResetWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            _lastAlertUtcById.Clear();
        }

        return Task.FromResult("runtime health worker state reset");
    }

    /// <summary>
    /// 验证运行时健康评估器状态是否已重置。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private Task<bool> VerifyWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            return Task.FromResult(_lastAlertUtcById.Count == 0);
        }
    }
}
