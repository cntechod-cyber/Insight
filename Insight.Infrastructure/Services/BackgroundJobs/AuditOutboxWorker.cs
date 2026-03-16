using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;

/// <summary>
/// 审计 Outbox 后台工作服务。
/// </summary>
public class AuditOutboxWorker : BackgroundService
{
    /// <summary>
    /// 作用域工厂。
    /// </summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<AuditOutboxWorker> _logger;

    /// <summary>
    /// Outbox 配置选项。
    /// </summary>
    private readonly AuditOutboxOptions _options;

    /// <summary>
    /// 初始化审计 Outbox 后台工作服务实例。
    /// </summary>
    /// <param name="scopeFactory">作用域工厂。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="options">Outbox 配置选项。</param>
    public AuditOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<AuditOutboxWorker> logger, IOptions<AuditOutboxOptions> options)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// 执行后台轮询任务。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecuteOnceCoreAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Audit outbox worker loop failed");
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
    /// 执行单次 Outbox 处理。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ExecuteOnceAsync(CancellationToken cancellationToken)
    {
        await ExecuteOnceCoreAsync(cancellationToken);
    }

    /// <summary>
    /// 执行单次处理的核心逻辑。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected virtual async Task ExecuteOnceCoreAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<AuditOutboxProcessor>();
        await processor.ProcessBatchAsync(cancellationToken);
    }

    /// <summary>
    /// 按配置进行轮询延迟。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected virtual Task DelayAsync(CancellationToken cancellationToken)
    {
        var pollSeconds = _options.PollIntervalSeconds > 0 ? _options.PollIntervalSeconds : 2;
        return Task.Delay(TimeSpan.FromSeconds(pollSeconds), cancellationToken);
    }
}


