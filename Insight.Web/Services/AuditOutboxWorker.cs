using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services;

public class AuditOutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AuditOutboxWorker> _logger;
    private readonly AuditOutboxOptions _options;

    public AuditOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<AuditOutboxWorker> logger, IOptions<AuditOutboxOptions> options)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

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

    public async Task ExecuteOnceAsync(CancellationToken cancellationToken)
    {
        await ExecuteOnceCoreAsync(cancellationToken);
    }

    protected virtual async Task ExecuteOnceCoreAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<AuditOutboxProcessor>();
        await processor.ProcessBatchAsync(cancellationToken);
    }

    protected virtual Task DelayAsync(CancellationToken cancellationToken)
    {
        var pollSeconds = _options.PollIntervalSeconds > 0 ? _options.PollIntervalSeconds : 2;
        return Task.Delay(TimeSpan.FromSeconds(pollSeconds), cancellationToken);
    }
}
