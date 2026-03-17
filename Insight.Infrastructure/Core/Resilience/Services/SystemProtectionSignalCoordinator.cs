using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Resilience.Options;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 系统保护信号协调器。
/// </summary>
public sealed class SystemProtectionSignalCoordinator : ISystemProtectionSignalSink
{
    /// <summary>
    /// 聚合窗口内的信号时间戳集合。
    /// </summary>
    private readonly Dictionary<string, Queue<DateTime>> _signalOccurrences = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _stateStore;

    /// <summary>
    /// 系统保护自动化配置选项。
    /// </summary>
    private readonly SystemProtectionAutomationOptions _options;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SystemProtectionSignalCoordinator> _logger;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化系统保护信号协调器实例。
    /// </summary>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    /// <param name="options">系统保护自动化配置选项。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public SystemProtectionSignalCoordinator(ISystemProtectionStateStore stateStore, IOptions<SystemProtectionAutomationOptions> options, ILogger<SystemProtectionSignalCoordinator> logger, ITimeProvider? timeProvider = null)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 上报系统保护信号并输出协调决策。
    /// </summary>
    /// <param name="signal">系统保护信号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>协调决策结果。</returns>
    public Task<SystemProtectionCoordinationDecision> ReportAsync(SystemProtectionSignal signal, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        if (signal == null)
        {
            throw new ArgumentNullException(nameof(signal));
        }

        int threshold = ResolveThreshold(signal);
        if (!_options.Enabled)
        {
            return Task.FromResult(new SystemProtectionCoordinationDecision(
                false,
                false,
                signal.SuggestedMode,
                "system protection automation disabled",
                0,
                threshold));
        }

        if (!IsModeChangeEligible(signal.Source))
        {
            _logger.LogInformation(
                "system protection signal ignored for mode-change coordination. source={Source}, signal={SignalName}, reason={Reason}",
                signal.Source,
                signal.Name,
                signal.Reason);
            return Task.FromResult(new SystemProtectionCoordinationDecision(
                false,
                false,
                signal.SuggestedMode,
                $"signal source {signal.Source} is not eligible for mode changes",
                0,
                threshold));
        }

        int observedCount = RecordSignal(signal);
        bool shouldRecommend = observedCount >= threshold;
        bool shouldApply = shouldRecommend && _options.AutoApplyModeChanges;
        string reason = $"{signal.Source}:{signal.Name}:{signal.Reason}";

        if (!shouldRecommend)
        {
            return Task.FromResult(new SystemProtectionCoordinationDecision(
                false,
                false,
                signal.SuggestedMode,
                reason,
                observedCount,
                threshold));
        }

        SystemProtectionStateSnapshot currentSnapshot = _stateStore.GetCurrent();
        if (shouldApply && currentSnapshot.Mode != signal.SuggestedMode)
        {
            _stateStore.SetMode(signal.SuggestedMode, $"auto-protection:{reason}", _timeProvider.UtcNow, "system-protection-coordinator");
        }

        _logger.LogWarning(
            "system protection signal coordinated. source={Source}, signal={SignalName}, suggested_mode={Mode}, observed_count={ObservedCount}, threshold={Threshold}, auto_applied={AutoApplied}, current_mode={CurrentMode}, reason={Reason}",
            signal.Source,
            signal.Name,
            signal.SuggestedMode,
            observedCount,
            threshold,
            shouldApply && currentSnapshot.Mode != signal.SuggestedMode,
            currentSnapshot.Mode,
            signal.Reason);

        return Task.FromResult(new SystemProtectionCoordinationDecision(
            true,
            shouldApply,
            signal.SuggestedMode,
            reason,
            observedCount,
            threshold));
    }

    /// <summary>
    /// 判断信号来源是否允许参与保护模式变更。
    /// </summary>
    /// <param name="source">信号来源。</param>
    /// <returns>是否允许参与保护模式变更。</returns>
    private bool IsModeChangeEligible(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return false;
        }

        return _options.AllowedSignalSources.Any(item =>
            string.Equals(item, source, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 记录信号并返回当前窗口内的观测数量。
    /// </summary>
    /// <param name="signal">系统保护信号。</param>
    /// <returns>当前窗口内的观测数量。</returns>
    private int RecordSignal(SystemProtectionSignal signal)
    {
        DateTime now = signal.OccurredAtUtc == default ? _timeProvider.UtcNow : signal.OccurredAtUtc;
        TimeSpan window = TimeSpan.FromSeconds(_options.SignalWindowSeconds > 0 ? _options.SignalWindowSeconds : 300);
        string key = $"{signal.Source}:{signal.Name}:{signal.SuggestedMode}";

        lock (_syncRoot)
        {
            if (!_signalOccurrences.TryGetValue(key, out Queue<DateTime>? occurrences))
            {
                occurrences = new Queue<DateTime>();
                _signalOccurrences[key] = occurrences;
            }

            occurrences.Enqueue(now);
            while (occurrences.Count > 0 && now - occurrences.Peek() > window)
            {
                occurrences.Dequeue();
            }

            return occurrences.Count;
        }
    }

    /// <summary>
    /// 解析信号阈值。
    /// </summary>
    /// <param name="signal">系统保护信号。</param>
    /// <returns>触发阈值。</returns>
    private int ResolveThreshold(SystemProtectionSignal signal)
    {
        if (signal.Threshold > 0)
        {
            return signal.Threshold;
        }

        return _options.DefaultThreshold > 0 ? _options.DefaultThreshold : 3;
    }
}
