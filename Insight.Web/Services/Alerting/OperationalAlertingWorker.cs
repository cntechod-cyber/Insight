using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Models.Enums;
using Insight.Web.Services.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services.Alerting;

/// <summary>
/// 运行时告警评估后台服务。
/// </summary>
public sealed class OperationalAlertingWorker : BackgroundService
{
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
    /// 就绪探针异常采样窗口。
    /// </summary>
    private readonly Queue<bool> _readinessUnhealthyWindow = new();

    /// <summary>
    /// 就绪探针异常样本总数。
    /// </summary>
    private int _readinessUnhealthyCount;

    /// <summary>
    /// 初始化运行时告警评估后台服务实例。
    /// </summary>
    /// <param name="alertingOptions">告警配置选项。</param>
    /// <param name="auditMessageQueueOptions">消息队列配置选项。</param>
    /// <param name="healthCheckService">健康检查服务。</param>
    /// <param name="serviceScopeFactory">作用域工厂。</param>
    /// <param name="logger">日志记录器。</param>
    public OperationalAlertingWorker(IOptions<AlertingOptions> alertingOptions, IOptions<AuditMessageQueueOptions> auditMessageQueueOptions, HealthCheckService healthCheckService, IServiceScopeFactory serviceScopeFactory, ILogger<OperationalAlertingWorker> logger)
    {
        _alertingOptions = alertingOptions?.Value ?? throw new ArgumentNullException(nameof(alertingOptions));
        _auditMessageQueueOptions = auditMessageQueueOptions?.Value ?? throw new ArgumentNullException(nameof(auditMessageQueueOptions));
        _healthCheckService = healthCheckService ?? throw new ArgumentNullException(nameof(healthCheckService));
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
        if (!_alertingOptions.Enabled)
        {
            return;
        }

        await EvaluateReadinessFailureRateAsync(cancellationToken);
        await EvaluateRabbitMqPublishFailureRateAsync(cancellationToken);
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
            _logger.LogWarning("alert triggered: readiness unhealthy rate threshold reached. oncall={OnCall}, rate={Rate:F4}, threshold={Threshold:F4}, samples={Samples}", _alertingOptions.OnCall, unhealthyRate, _alertingOptions.Rules.HealthReady5xxRateThreshold, _readinessUnhealthyWindow.Count);
        }
    }

    private async Task EvaluateRabbitMqPublishFailureRateAsync(CancellationToken cancellationToken)
    {
        if (!string.Equals(_auditMessageQueueOptions.Provider, "RabbitMQ", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        int lookbackMinutes = _alertingOptions.Rules.RabbitMqLookbackMinutes > 0 ? _alertingOptions.Rules.RabbitMqLookbackMinutes : 10;
        DateTime thresholdTime = DateTime.UtcNow.AddMinutes(-lookbackMinutes);
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        int total = await dbContext.AuditLogOutboxes.CountAsync(
            x => x.CreatedAtUtc >= thresholdTime
                && (x.Status == OutboxStatus.Completed || x.Status == OutboxStatus.Failed || x.Status == OutboxStatus.DeadLetter),
            cancellationToken);
        int minSampleCount = _alertingOptions.Rules.MinSampleCount > 0 ? _alertingOptions.Rules.MinSampleCount : 5;
        if (total < minSampleCount)
        {
            return;
        }

        int failed = await dbContext.AuditLogOutboxes.CountAsync(
            x => x.CreatedAtUtc >= thresholdTime
                && (x.Status == OutboxStatus.Failed || x.Status == OutboxStatus.DeadLetter),
            cancellationToken);
        double failureRate = total <= 0 ? 0d : (double)failed / total;
        if (failureRate >= _alertingOptions.Rules.RabbitMqPublishFailureRateThreshold)
        {
            _logger.LogWarning("alert triggered: rabbitmq publish failure rate threshold reached. oncall={OnCall}, rate={Rate:F4}, threshold={Threshold:F4}, total={Total}, failed={Failed}, lookbackMinutes={LookbackMinutes}", _alertingOptions.OnCall, failureRate, _alertingOptions.Rules.RabbitMqPublishFailureRateThreshold, total, failed, lookbackMinutes);
        }
    }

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
}
