using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Insight.Tests.Web;

internal sealed class TestableAuditOutboxWorker : AuditOutboxWorker
{
    private readonly Func<CancellationToken, Task>? _executeOverride;
    private readonly Func<CancellationToken, Task>? _delayOverride;

    public TestableAuditOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<AuditOutboxWorker> logger, IOptions<AuditOutboxOptions> options, Func<CancellationToken, Task>? executeOverride = null, Func<CancellationToken, Task>? delayOverride = null)
        : base(scopeFactory, logger, options)
    {
        _executeOverride = executeOverride;
        _delayOverride = delayOverride;
    }

    public Task RunExecuteAsync(CancellationToken cancellationToken)
    {
        return ExecuteAsync(cancellationToken);
    }

    public Task RunDelayAsync(CancellationToken cancellationToken)
    {
        return DelayAsync(cancellationToken);
    }

    protected override Task ExecuteOnceCoreAsync(CancellationToken cancellationToken)
    {
        if (_executeOverride != null)
        {
            return _executeOverride(cancellationToken);
        }

        return base.ExecuteOnceCoreAsync(cancellationToken);
    }

    protected override Task DelayAsync(CancellationToken cancellationToken)
    {
        if (_delayOverride != null)
        {
            return _delayOverride(cancellationToken);
        }

        return base.DelayAsync(cancellationToken);
    }
}


