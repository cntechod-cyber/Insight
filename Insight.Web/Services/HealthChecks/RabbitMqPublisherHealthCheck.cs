using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services.HealthChecks;

/// <summary>
/// RabbitMQ 发布器健康检查实现。
/// </summary>
public sealed class RabbitMqPublisherHealthCheck : IHealthCheck
{
    /// <summary>
    /// 审计消息队列配置项。
    /// </summary>
    private readonly AuditMessageQueueOptions _options;

    /// <summary>
    /// 服务提供器。
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 初始化 RabbitMQ 发布器健康检查实例。
    /// </summary>
    /// <param name="options">审计消息队列配置项。</param>
    /// <param name="serviceProvider">服务提供器。</param>
    public RabbitMqPublisherHealthCheck(IOptions<AuditMessageQueueOptions> options, IServiceProvider serviceProvider)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// 执行发布器健康检查。
    /// </summary>
    /// <param name="context">健康检查上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>健康检查结果。</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(_options.Provider, "RabbitMQ", StringComparison.OrdinalIgnoreCase))
        {
            return HealthCheckResult.Healthy("rabbitmq provider disabled");
        }

        if (string.IsNullOrWhiteSpace(_options.RabbitMqConnectionString)
            || string.IsNullOrWhiteSpace(_options.RabbitMqExchange)
            || string.IsNullOrWhiteSpace(_options.RabbitMqRoutingKey)
            || string.IsNullOrWhiteSpace(_options.RabbitMqQueue))
        {
            return HealthCheckResult.Unhealthy("rabbitmq publisher config is invalid");
        }

        IRabbitMqPublishExecutor? publishExecutor = _serviceProvider.GetService<IRabbitMqPublishExecutor>();
        if (publishExecutor == null)
        {
            return HealthCheckResult.Unhealthy("rabbitmq publish executor is not registered");
        }

        try
        {
            await publishExecutor.ProbeAsync(_options.RabbitMqConnectionString, cancellationToken);
            return HealthCheckResult.Healthy("rabbitmq publisher ready");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("rabbitmq connectivity probe failed", ex);
        }
    }
}


