using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Models.Enums;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 运行时告警评估后台服务。
/// </summary>
public sealed class OperationalAlertingWorker : BackgroundService
{
    /// <summary>
    /// 就绪探针异常率告警标识。
    /// </summary>
    private const string ReadinessFailureRateAlertId = "readiness.unhealthy_rate";

    /// <summary>
    /// RabbitMQ 发布失败率告警标识。
    /// </summary>
    private const string RabbitMqFailureRateAlertId = "rabbitmq.publish_failure_rate";

    /// <summary>
    /// 告警配置选项。
    /// </summary>
    private readonly AlertingOptions _alertingOptions;

    /// <summary>
    /// 消息队列配置选项。
    /// </summary>
    private readonly AuditMessageQueueOptions _auditMessageQueueOptions;

    /// <summary>
    /// 健康检查服务。
    /// </summary>
    private readonly HealthCheckService _healthCheckService;

    /// <summary>
    /// 作用域工厂。
    /// </summary>
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<OperationalAlertingWorker> _logger;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 就绪探针异常采样窗口。
    /// </summary>
    private readonly Queue<bool> _readinessUnhealthyWindow = new();

    /// <summary>
    /// 就绪探针异常样本总数。
    /// </summary>
    private int _readinessUnhealthyCount;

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
    /// 初始化运行时告警评估后台服务实例。
    /// </summary>
    /// <param name="alertingOptions">告警配置选项。</param>
    /// <param name="auditMessageQueueOptions">消息队列配置选项。</param>
    /// <param name="healthCheckService">健康检查服务。</param>
    /// <param name="serviceScopeFactory">作用域工厂。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public OperationalAlertingWorker(IOptions<AlertingOptions> alertingOptions, IOptions<AuditMessageQueueOptions> auditMessageQueueOptions, HealthCheckService healthCheckService, IServiceScopeFactory serviceScopeFactory, ILogger<OperationalAlertingWorker> logger, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null)
    {
        _alertingOptions = alertingOptions?.Value ?? throw new ArgumentNullException(nameof(alertingOptions));
        _auditMessageQueueOptions = auditMessageQueueOptions?.Value ?? throw new ArgumentNullException(nameof(auditMessageQueueOptions));
        _healthCheckService = healthCheckService ?? throw new ArgumentNullException(nameof(healthCheckService));
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "OperationalAlertingWorker",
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
                _logger.LogError(ex, "operational alerting loop failed");
            }

            try
            {
                await DelayAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    /// <summary>
    /// 执行一次告警评估。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ExecuteOnceAsync(CancellationToken cancellationToken = default)
    {
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("OperationalAlertingWorker", RuntimeComponentType.BackgroundWorker, startedAtUtc, "evaluation-started");
        if (!_alertingOptions.Enabled)
        {
            return;
        }

        await EvaluateReadinessFailureRateAsync(cancellationToken);
        await EvaluateRabbitMqPublishFailureRateAsync(cancellationToken);
        long progressValue = Interlocked.Increment(ref _completedEvaluations);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("OperationalAlertingWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, null, latencyMs, "evaluation-completed");
    }

    /// <summary>
    /// 按配置执行评估间隔。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private Task DelayAsync(CancellationToken cancellationToken)
    {
        int intervalSeconds = _alertingOptions.EvaluationIntervalSeconds > 0 ? _alertingOptions.EvaluationIntervalSeconds : 30;
        return Task.Delay(TimeSpan.FromSeconds(intervalSeconds), cancellationToken);
    }

    /// <summary>
    /// 评估就绪探针异常率。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EvaluateReadinessFailureRateAsync(CancellationToken cancellationToken)
    {
        HealthReport report = await _healthCheckService.CheckHealthAsync(
            registration => registration.Tags.Contains("ready", StringComparer.OrdinalIgnoreCase),
            cancellationToken);
        bool unhealthy = report.Status == HealthStatus.Unhealthy;
        EnqueueReadinessSample(unhealthy);

        int minSampleCount = _alertingOptions.Rules.MinSampleCount > 0 ? _alertingOptions.Rules.MinSampleCount : 5;
        if (_readinessUnhealthyWindow.Count < minSampleCount)
        {
            return;
        }

        double unhealthyRate = (double)_readinessUnhealthyCount / _readinessUnhealthyWindow.Count;
        if (unhealthyRate >= _alertingOptions.Rules.HealthReady5xxRateThreshold)
        {
            bool emitted = TryLogAlert(
                ReadinessFailureRateAlertId,
                "readiness_unhealthy_rate",
                unhealthyRate,
                _alertingOptions.Rules.HealthReady5xxRateThreshold,
                new Dictionary<string, object?>
                {
                    ["samples"] = _readinessUnhealthyWindow.Count,
                    ["windowSize"] = _alertingOptions.Rules.SampleWindowSize > 0 ? _alertingOptions.Rules.SampleWindowSize : 20,
                    ["minSampleCount"] = minSampleCount
                });
            if (emitted)
            {
                await ReportProtectionSignalAsync("readiness_unhealthy_rate", "就绪探针异常率超过阈值。", SystemProtectionMode.ReadOnlyDegraded, 1, cancellationToken);
            }
        }
    }

    /// <summary>
    /// 评估 RabbitMQ 发布失败率。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EvaluateRabbitMqPublishFailureRateAsync(CancellationToken cancellationToken)
    {
        if (!string.Equals(_auditMessageQueueOptions.Provider, "RabbitMQ", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        int lookbackMinutes = _alertingOptions.Rules.RabbitMqLookbackMinutes > 0 ? _alertingOptions.Rules.RabbitMqLookbackMinutes : 10;
        DateTime thresholdTime = _timeProvider.UtcNow.AddMinutes(-lookbackMinutes);
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        int total = await dbContext.AuditLogOutboxes.CountAsync(
            item => item.CreatedAtUtc >= thresholdTime
                && (item.Status == OutboxStatus.Completed || item.Status == OutboxStatus.Failed || item.Status == OutboxStatus.DeadLetter),
            cancellationToken);
        int minSampleCount = _alertingOptions.Rules.MinSampleCount > 0 ? _alertingOptions.Rules.MinSampleCount : 5;
        if (total < minSampleCount)
        {
            return;
        }

        int failed = await dbContext.AuditLogOutboxes.CountAsync(
            item => item.CreatedAtUtc >= thresholdTime
                && (item.Status == OutboxStatus.Failed || item.Status == OutboxStatus.DeadLetter),
            cancellationToken);
        double failureRate = total <= 0 ? 0d : (double)failed / total;
        if (failureRate >= _alertingOptions.Rules.RabbitMqPublishFailureRateThreshold)
        {
            bool emitted = TryLogAlert(
                RabbitMqFailureRateAlertId,
                "rabbitmq_publish_failure_rate",
                failureRate,
                _alertingOptions.Rules.RabbitMqPublishFailureRateThreshold,
                new Dictionary<string, object?>
                {
                    ["total"] = total,
                    ["failed"] = failed,
                    ["lookbackMinutes"] = lookbackMinutes,
                    ["minSampleCount"] = minSampleCount
                });
            if (emitted)
            {
                await ReportProtectionSignalAsync("rabbitmq_publish_failure_rate", "RabbitMQ 发布失败率超过阈值。", SystemProtectionMode.ReadOnlyDegraded, 1, cancellationToken);
            }
        }
    }

    /// <summary>
    /// 写入就绪探针样本。
    /// </summary>
    /// <param name="unhealthy">是否异常。</param>
    private void EnqueueReadinessSample(bool unhealthy)
    {
        int sampleWindowSize = _alertingOptions.Rules.SampleWindowSize > 0 ? _alertingOptions.Rules.SampleWindowSize : 20;
        _readinessUnhealthyWindow.Enqueue(unhealthy);
        if (unhealthy)
        {
            _readinessUnhealthyCount++;
        }

        while (_readinessUnhealthyWindow.Count > sampleWindowSize)
        {
            bool removed = _readinessUnhealthyWindow.Dequeue();
            if (removed)
            {
                _readinessUnhealthyCount--;
            }
        }
    }

    /// <summary>
    /// 记录告警日志并返回是否真正触发告警。
    /// </summary>
    /// <param name="alertId">告警标识。</param>
    /// <param name="ruleName">规则名称。</param>
    /// <param name="currentValue">当前值。</param>
    /// <param name="threshold">阈值。</param>
    /// <param name="details">明细。</param>
    /// <returns>是否真正触发告警。</returns>
    private bool TryLogAlert(string alertId, string ruleName, double currentValue, double threshold, IReadOnlyDictionary<string, object?> details)
    {
        DateTime utcNow = _timeProvider.UtcNow;
        int suppressionWindowSeconds = _alertingOptions.SuppressionWindowSeconds > 0 ? _alertingOptions.SuppressionWindowSeconds : 300;
        if (_lastAlertUtcById.TryGetValue(alertId, out DateTime lastAlertUtc))
        {
            TimeSpan elapsed = utcNow - lastAlertUtc;
            if (elapsed < TimeSpan.FromSeconds(suppressionWindowSeconds))
            {
                string suppressedDetailsJson = SerializeDetails(new Dictionary<string, object?>
                {
                    ["elapsedSeconds"] = Math.Round(elapsed.TotalSeconds, 2),
                    ["suppressionWindowSeconds"] = suppressionWindowSeconds
                });
                _logger.LogInformation(
                    "alert event suppressed. alert_id={AlertId}, rule={RuleName}, details_json={DetailsJson}",
                    alertId,
                    ruleName,
                    suppressedDetailsJson);
                return false;
            }
        }

        string detailsJson = SerializeDetails(details);
        _lastAlertUtcById[alertId] = utcNow;
        _logger.LogWarning(
            "alert event triggered. alert_id={AlertId}, rule={RuleName}, severity={Severity}, oncall={OnCall}, current_value={CurrentValue:F4}, threshold={Threshold:F4}, suppression_window_seconds={SuppressionWindowSeconds}, details_json={DetailsJson}, triggered_at_utc={TriggeredAtUtc:O}",
            alertId,
            ruleName,
            "warning",
            _alertingOptions.OnCall,
            currentValue,
            threshold,
            suppressionWindowSeconds,
            detailsJson,
            utcNow);
        return true;
    }

    /// <summary>
    /// 上报运行时告警关联的系统保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">信号原因。</param>
    /// <param name="mode">建议保护模式。</param>
    /// <param name="threshold">触发阈值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, SystemProtectionMode mode, int threshold, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "operational-alerting",
                signalName,
                reason,
                mode,
                threshold,
                _timeProvider.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// 序列化告警明细。
    /// </summary>
    /// <param name="details">明细对象。</param>
    /// <returns>序列化后的 JSON 文本。</returns>
    private static string SerializeDetails(IReadOnlyDictionary<string, object?> details)
    {
        return JsonSerializer.Serialize(details);
    }

    /// <summary>
    /// 重置后台评估器内部状态。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置结果描述。</returns>
    private Task<string> ResetWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            _readinessUnhealthyWindow.Clear();
            _readinessUnhealthyCount = 0;
            _lastAlertUtcById.Clear();
        }

        return Task.FromResult("operational alerting worker state reset");
    }

    /// <summary>
    /// 验证后台评估器内部状态是否已重置。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private Task<bool> VerifyWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            return Task.FromResult(_readinessUnhealthyWindow.Count == 0 && _readinessUnhealthyCount == 0 && _lastAlertUtcById.Count == 0);
        }
    }
}
