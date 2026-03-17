using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Core.Enums;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Models.Enums;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Web.Core.Observability.Interfaces;
using Insight.Web.Core.Observability.Models;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 入侵检测后台服务。
/// </summary>
public sealed class IntrusionDetectionWorker : BackgroundService
{
    /// <summary>
    /// 可疑状态码集合。
    /// </summary>
    private static readonly HashSet<int> SuspiciousStatusCodes =
    [
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status423Locked,
        StatusCodes.Status429TooManyRequests
    ];

    /// <summary>
    /// 入侵检测配置选项。
    /// </summary>
    private readonly IntrusionDetectionOptions _options;

    /// <summary>
    /// 请求观测存储接口。
    /// </summary>
    private readonly IRequestObservationStore _requestObservationStore;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<IntrusionDetectionWorker> _logger;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 系统安全检测事件存储接口。
    /// </summary>
    private readonly ISystemSecurityDetectionStore _detectionStore;

    /// <summary>
    /// 入侵检测策略存储接口。
    /// </summary>
    private readonly IIntrusionDetectionPolicyStore _policyStore;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 上次告警触发时间记录。
    /// </summary>
    private readonly Dictionary<string, DateTime> _lastAlertUtcById = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 内部状态同步锁。
    /// </summary>
    private readonly object _stateSyncRoot = new();

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 已完成评估次数。
    /// </summary>
    private long _completedEvaluations;

    /// <summary>
    /// 初始化入侵检测后台服务实例。
    /// </summary>
    /// <param name="options">入侵检测配置选项。</param>
    /// <param name="requestObservationStore">请求观测存储接口。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public IntrusionDetectionWorker(IOptions<IntrusionDetectionOptions> options, IRequestObservationStore requestObservationStore, ILogger<IntrusionDetectionWorker> logger, ISystemSecurityDetectionStore detectionStore, IIntrusionDetectionPolicyStore policyStore, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _requestObservationStore = requestObservationStore ?? throw new ArgumentNullException(nameof(requestObservationStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _detectionStore = detectionStore ?? throw new ArgumentNullException(nameof(detectionStore));
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "IntrusionDetectionWorker",
            ComponentRecoveryKind.RestartWorker,
            "Platform",
            ResetWorkerStateAsync,
            VerifyWorkerStateAsync));
    }

    /// <summary>
    /// 执行后台检测循环。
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
                _logger.LogError(ex, "intrusion detection loop failed");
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
    /// 执行一次入侵检测评估。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ExecuteOnceAsync(CancellationToken cancellationToken = default)
    {
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("IntrusionDetectionWorker", RuntimeComponentType.BackgroundWorker, startedAtUtc, "evaluation-started");
        if (!_options.Enabled)
        {
            return;
        }

        DateTime sinceUtc = _timeProvider.UtcNow.AddSeconds(-(_options.LookbackSeconds > 0 ? _options.LookbackSeconds : 120));
        IReadOnlyCollection<RequestObservation> observations = _requestObservationStore.GetSince(sinceUtc);
        if (observations.Count == 0)
        {
            return;
        }

        await EvaluateRequestBurstAsync(observations, cancellationToken);
        await EvaluateSensitiveProbeAsync(observations, cancellationToken);
        await EvaluateAbnormalSourceIpAsync(observations, cancellationToken);
        long progressValue = Interlocked.Increment(ref _completedEvaluations);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("IntrusionDetectionWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, observations.Count, latencyMs, "evaluation-completed");
    }

    /// <summary>
    /// 评估来源 IP 的请求爆发风险。
    /// </summary>
    /// <param name="observations">请求观测列表。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EvaluateRequestBurstAsync(IReadOnlyCollection<RequestObservation> observations, CancellationToken cancellationToken)
    {
        int threshold = _options.RequestsPerIpThreshold > 0 ? _options.RequestsPerIpThreshold : 120;
        foreach (var group in observations.GroupBy(item => item.ClientIp))
        {
            if (IsTrustedClientIp(group.Key) || IsInternalScanner(group))
            {
                continue;
            }

            if (group.Count() < threshold)
            {
                continue;
            }

            string alertId = $"intrusion.request_burst:{group.Key}";
            if (!TryLogAlert(alertId, "abnormal_request_burst", $"detected abnormal request burst from {group.Key}", new Dictionary<string, object?>
            {
                ["clientIp"] = group.Key,
                ["count"] = group.Count(),
                ["threshold"] = threshold
            }))
            {
                continue;
            }

            RecordDetection("abnormal_request_burst", $"检测到来源 IP {group.Key} 在短时间内出现请求爆发。", group.Key);
            await ReportProtectionSignalAsync(
                "abnormal_request_burst",
                $"检测到来源 IP {group.Key} 在短时间内出现请求爆发。",
                SystemProtectionMode.ReadOnlyDegraded,
                cancellationToken);
        }
    }

    /// <summary>
    /// 评估敏感接口探测行为。
    /// </summary>
    /// <param name="observations">请求观测列表。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EvaluateSensitiveProbeAsync(IReadOnlyCollection<RequestObservation> observations, CancellationToken cancellationToken)
    {
        int threshold = _options.SensitiveEndpointProbeThreshold > 0 ? _options.SensitiveEndpointProbeThreshold : 5;
        int distinctThreshold = _options.DistinctSensitivePathThreshold > 0 ? _options.DistinctSensitivePathThreshold : 3;
        var suspiciousObservations = observations
            .Where(IsSensitiveProbeCandidate)
            .ToArray();

        foreach (var group in suspiciousObservations.GroupBy(item => item.ClientIp))
        {
            if (IsTrustedClientIp(group.Key) || IsInternalScanner(group))
            {
                continue;
            }

            int total = group.Count();
            int distinctPathCount = group.Select(item => item.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (total < threshold && distinctPathCount < distinctThreshold)
            {
                continue;
            }

            string alertId = $"intrusion.sensitive_probe:{group.Key}";
            if (!TryLogAlert(alertId, "sensitive_endpoint_probe", $"detected sensitive endpoint probe from {group.Key}", new Dictionary<string, object?>
            {
                ["clientIp"] = group.Key,
                ["count"] = total,
                ["distinctPathCount"] = distinctPathCount,
                ["threshold"] = threshold,
                ["distinctThreshold"] = distinctThreshold
            }))
            {
                continue;
            }

            RecordDetection("sensitive_endpoint_probe", $"检测到来源 IP {group.Key} 对敏感接口进行探测。", group.Key);
            await ReportProtectionSignalAsync(
                "sensitive_endpoint_probe",
                $"检测到来源 IP {group.Key} 对敏感接口进行探测。",
                SystemProtectionMode.EmergencyLocked,
                cancellationToken);
        }
    }

    /// <summary>
    /// 评估异常来源 IP。
    /// </summary>
    /// <param name="observations">请求观测列表。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EvaluateAbnormalSourceIpAsync(IReadOnlyCollection<RequestObservation> observations, CancellationToken cancellationToken)
    {
        int threshold = _options.SuspiciousRequestThreshold > 0 ? _options.SuspiciousRequestThreshold : 8;
        int distinctThreshold = _options.DistinctSuspiciousPathThreshold > 0 ? _options.DistinctSuspiciousPathThreshold : 4;
        var suspiciousObservations = observations
            .Where(item => SuspiciousStatusCodes.Contains(item.StatusCode))
            .ToArray();

        foreach (var group in suspiciousObservations.GroupBy(item => item.ClientIp))
        {
            if (IsTrustedClientIp(group.Key) || IsInternalScanner(group))
            {
                continue;
            }

            int total = group.Count();
            int distinctPathCount = group.Select(item => item.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (total < threshold || distinctPathCount < distinctThreshold)
            {
                continue;
            }

            string alertId = $"intrusion.abnormal_source:{group.Key}";
            if (!TryLogAlert(alertId, "abnormal_source_ip", $"detected abnormal source ip {group.Key}", new Dictionary<string, object?>
            {
                ["clientIp"] = group.Key,
                ["count"] = total,
                ["distinctPathCount"] = distinctPathCount,
                ["threshold"] = threshold,
                ["distinctThreshold"] = distinctThreshold
            }))
            {
                continue;
            }

            RecordDetection("abnormal_source_ip", $"检测到来源 IP {group.Key} 出现高频异常访问行为。", group.Key);
            await ReportProtectionSignalAsync(
                "abnormal_source_ip",
                $"检测到来源 IP {group.Key} 出现高频异常访问行为。",
                SystemProtectionMode.ReadOnlyDegraded,
                cancellationToken);
        }
    }

    /// <summary>
    /// 判断观测是否属于敏感接口探测候选。
    /// </summary>
    /// <param name="observation">请求观测。</param>
    /// <returns>是否属于敏感接口探测候选。</returns>
    private bool IsSensitiveProbeCandidate(RequestObservation observation)
    {
        if (!SuspiciousStatusCodes.Contains(observation.StatusCode))
        {
            return false;
        }

        if (IsAllowedProbePath(observation.Path))
        {
            return false;
        }

        return _options.SensitivePathPrefixes.Any(prefix =>
            observation.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 判断是否为可信客户端 IP。
    /// </summary>
    /// <param name="clientIp">客户端 IP。</param>
    /// <returns>是否可信。</returns>
    private bool IsTrustedClientIp(string clientIp)
    {
        return _policyStore.GetCurrent().TrustedClientIps.Any(item => string.Equals(item, clientIp, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 判断是否为内部扫描器。
    /// </summary>
    /// <param name="observations">同一来源 IP 的观测集合。</param>
    /// <returns>是否为内部扫描器。</returns>
    private bool IsInternalScanner(IEnumerable<RequestObservation> observations)
    {
        IReadOnlyCollection<string> tokens = _policyStore.GetCurrent().InternalScannerTokens;
        if (tokens.Count == 0)
        {
            return false;
        }

        return observations.Any(item => tokens.Any(token =>
            !string.IsNullOrWhiteSpace(token)
            && item.UserAgent.Contains(token, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// 判断是否为允许探测的路径。
    /// </summary>
    /// <param name="path">请求路径。</param>
    /// <returns>是否允许探测。</returns>
    private bool IsAllowedProbePath(string path)
    {
        return _policyStore.GetCurrent().AllowedProbePaths.Any(item =>
            string.Equals(item, path, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 记录入侵告警日志并返回是否真正触发。
    /// </summary>
    /// <param name="alertId">告警标识。</param>
    /// <param name="ruleName">规则名称。</param>
    /// <param name="message">描述信息。</param>
    /// <param name="details">明细数据。</param>
    /// <returns>是否真正触发。</returns>
    private bool TryLogAlert(string alertId, string ruleName, string message, IReadOnlyDictionary<string, object?> details)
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
            "intrusion alert triggered. alert_id={AlertId}, rule={RuleName}, message={Message}, details={Details}",
            alertId,
            ruleName,
            message,
            string.Join(", ", details.Select(item => $"{item.Key}={item.Value}")));
        return true;
    }

    /// <summary>
    /// 上报入侵检测关联的系统保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">信号原因。</param>
    /// <param name="mode">建议保护模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, SystemProtectionMode mode, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "intrusion-detection",
                signalName,
                reason,
                mode,
                1,
                _timeProvider.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// 记录检测事件。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="target">目标标识。</param>
    private void RecordDetection(string signalName, string reason, string target)
    {
        _detectionStore.Record(new SystemSecurityDetectionEntry(
            "intrusion-detection",
            signalName,
            reason,
            target,
            false,
            null,
            _timeProvider.UtcNow));
    }

    /// <summary>
    /// 重置后台检测器内部状态。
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

        return Task.FromResult("intrusion detection worker state reset");
    }

    /// <summary>
    /// 验证后台检测器内部状态是否已重置。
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
