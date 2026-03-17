using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;

/// <summary>
/// 审计 Outbox 消息分发后台工作服务。
/// </summary>
public sealed class AuditOutboxMessageDispatchWorker : BackgroundService
{
    /// <summary>
    /// 审计 Outbox 消息消费者。
    /// </summary>
    private readonly IAuditOutboxMessageConsumer _auditOutboxMessageConsumer;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<AuditOutboxMessageDispatchWorker> _logger;

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 已分发消息总数。
    /// </summary>
    private long _dispatchedCount;

    /// <summary>
    /// 娑堣垂寰幆鎭㈠鍚屾閿併€?
    /// </summary>
    private readonly object _consumerLoopSyncRoot = new();

    /// <summary>
    /// 褰撳墠娑堣垂寰幆鍙栨秷婧愩€?
    /// </summary>
    private CancellationTokenSource? _consumerLoopCancellationSource;

    /// <summary>
    /// 初始化审计 Outbox 消息分发工作服务实例。
    /// </summary>
    /// <param name="auditOutboxMessageConsumer">审计 Outbox 消息消费者。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="componentRecoveryRegistry">组件恢复注册表。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public AuditOutboxMessageDispatchWorker(IAuditOutboxMessageConsumer auditOutboxMessageConsumer, ILogger<AuditOutboxMessageDispatchWorker> logger, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null, ITimeProvider? timeProvider = null)
    {
        _auditOutboxMessageConsumer = auditOutboxMessageConsumer ?? throw new ArgumentNullException(nameof(auditOutboxMessageConsumer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "AuditOutboxMessageDispatchWorker",
            ComponentRecoveryKind.RecoverConsumer,
            "Platform",
            RecoverConsumerAsync,
            VerifyConsumerAsync));
    }

    /// <summary>
    /// 持续消费并分发审计 Outbox 消息。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CancellationTokenSource consumerLoopCancellationSource = CreateConsumerLoopCancellationSource(stoppingToken);
            try
            {
                _runtimeComponentHealthRegistry?.ReportHeartbeat("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, _timeProvider.UtcNow, "consumer-started");
                await ConsumeCoreAsync(consumerLoopCancellationSource.Token);
                break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (OperationCanceledException) when (consumerLoopCancellationSource.IsCancellationRequested)
            {
                _runtimeComponentHealthRegistry?.ReportHeartbeat("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, _timeProvider.UtcNow, "consumer-restarted");
                continue;
            }
            catch (Exception ex)
            {
                _runtimeComponentHealthRegistry?.ReportFailure("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, _timeProvider.UtcNow, ex.Message);
                _logger.LogError(ex, "Audit outbox dispatch worker loop failed");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            finally
            {
                ClearConsumerLoopCancellationSource(consumerLoopCancellationSource);
            }
        }
    }

    /// <summary>
    /// 鎵ц娑堣垂涓庡垎鍙戠殑鏍稿績寰幆銆?
    /// </summary>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>琛ㄧず寮傛鎿嶄綔鐨勪换鍔°€?/returns>
    private async Task ConsumeCoreAsync(CancellationToken cancellationToken)
    {
        await foreach (AuditOutboxMessage message in _auditOutboxMessageConsumer.ConsumeAsync(cancellationToken))
        {
            long progressValue = Interlocked.Increment(ref _dispatchedCount);
            _runtimeComponentHealthRegistry?.ReportProgress("AuditOutboxMessageDispatchWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, null, null, "consumer-dispatched");
            _logger.LogInformation(
                "Audit outbox message dispatched. OutboxId={OutboxId}, EventType={EventType}, PublishedAt={PublishedAtUtc}",
                message.OutboxId,
                message.EventType,
                message.PublishedAtUtc);
        }
    }

    /// <summary>
    /// 鍒涘缓褰撳墠娑堣垂寰幆鍙栨秷婧愩€?
    /// </summary>
    /// <param name="stoppingToken">鍋滄浠ょ墝銆?/param>
    /// <returns>鍙栨秷婧愬疄渚嬨€?/returns>
    private CancellationTokenSource CreateConsumerLoopCancellationSource(CancellationToken stoppingToken)
    {
        CancellationTokenSource consumerLoopCancellationSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        lock (_consumerLoopSyncRoot)
        {
            CancellationTokenSource? previous = _consumerLoopCancellationSource;
            _consumerLoopCancellationSource = consumerLoopCancellationSource;
            previous?.Dispose();
        }

        return consumerLoopCancellationSource;
    }

    /// <summary>
    /// 娓呯悊褰撳墠娑堣垂寰幆鍙栨秷婧愩€?
    /// </summary>
    /// <param name="consumerLoopCancellationSource">寰呮竻鐞嗙殑鍙栨秷婧愩€?/param>
    private void ClearConsumerLoopCancellationSource(CancellationTokenSource consumerLoopCancellationSource)
    {
        lock (_consumerLoopSyncRoot)
        {
            if (ReferenceEquals(_consumerLoopCancellationSource, consumerLoopCancellationSource))
            {
                _consumerLoopCancellationSource = null;
            }
        }

        consumerLoopCancellationSource.Dispose();
    }

    /// <summary>
    /// 鎵ц娑堣垂绔仮澶嶏紝鍙栨秷褰撳墠寰幆浠ヨЕ鍙戦噸寤恒€?
    /// </summary>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>鎭㈠缁撴灉鎻忚堪銆?/returns>
    private Task<string> RecoverConsumerAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Exchange(ref _dispatchedCount, 0);
        lock (_consumerLoopSyncRoot)
        {
            _consumerLoopCancellationSource?.Cancel();
        }

        return Task.FromResult("audit outbox consumer loop restart requested");
    }

    /// <summary>
    /// 楠岃瘉娑堣垂绔彲浠ュ啀娆″垱寤哄娑堣垂杩唬鍣ㄣ€?
    /// </summary>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>鏄惁楠岃瘉鎴愬姛銆?/returns>
    private async Task<bool> VerifyConsumerAsync(CancellationToken cancellationToken)
    {
        await using IAsyncEnumerator<AuditOutboxMessage> enumerator = _auditOutboxMessageConsumer
            .ConsumeAsync(cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        return enumerator != null;
    }
}
