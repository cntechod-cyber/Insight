using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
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
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 组件恢复注册表。
    /// </summary>
    private readonly IComponentRecoveryRegistry? _componentRecoveryRegistry;

    /// <summary>
    /// 已处理的 Outbox 记录总数。
    /// </summary>
    private long _processedOutboxCount;

    /// <summary>
    /// 鎭㈠绾挎帶鍒剁殑鍚屾閿併€?
    /// </summary>
    private readonly object _recoverySyncRoot = new();

    /// <summary>
    /// 褰撳墠寤惰繜鍙栨秷婧愩€?
    /// </summary>
    private CancellationTokenSource? _delayCancellationSource;

    /// <summary>
    /// 初始化审计 Outbox 后台工作服务实例。
    /// </summary>
    /// <param name="scopeFactory">作用域工厂。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="options">Outbox 配置选项。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    public AuditOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<AuditOutboxWorker> logger, IOptions<AuditOutboxOptions> options, ITimeProvider? timeProvider = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        _componentRecoveryRegistry = componentRecoveryRegistry;
        _componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "AuditOutboxWorker",
            ComponentRecoveryKind.RestartWorker,
            "Platform",
            RecoverWorkerAsync,
            VerifyWorkerRecoveryAsync));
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
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("AuditOutboxWorker", RuntimeComponentType.BackgroundWorker, startedAtUtc, "poll-started");
        using IServiceScope scope = _scopeFactory.CreateScope();
        AuditOutboxProcessor processor = scope.ServiceProvider.GetRequiredService<AuditOutboxProcessor>();
        int processedCount = await processor.ProcessBatchAsync(cancellationToken);
        long progressValue = Interlocked.Add(ref _processedOutboxCount, processedCount);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("AuditOutboxWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, null, latencyMs, "poll-completed");
    }

    /// <summary>
    /// 按配置进行轮询延迟。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected virtual Task DelayAsync(CancellationToken cancellationToken)
    {
        int pollSeconds = _options.PollIntervalSeconds > 0 ? _options.PollIntervalSeconds : 2;
        return DelayCoreAsync(TimeSpan.FromSeconds(pollSeconds), cancellationToken);
    }

    /// <summary>
    /// 鎵ц鍙鎭㈠鍞ら啋鐨勫欢杩熴€?
    /// </summary>
    /// <param name="delay">寤惰繜鏃堕棿銆?/param>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>琛ㄧず寮傛鎿嶄綔鐨勪换鍔°€?/returns>
    private async Task DelayCoreAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        CancellationTokenSource delayCancellationSource = CreateDelayCancellationSource(cancellationToken);
        try
        {
            await Task.Delay(delay, delayCancellationSource.Token);
        }
        finally
        {
            ClearDelayCancellationSource(delayCancellationSource);
        }
    }

    /// <summary>
    /// 鍒涘缓褰撳墠寤惰繜鍙栨秷婧愩€?
    /// </summary>
    /// <param name="cancellationToken">鍋滄浠ょ墝銆?/param>
    /// <returns>寤惰繜鍙栨秷婧愩€?/returns>
    private CancellationTokenSource CreateDelayCancellationSource(CancellationToken cancellationToken)
    {
        CancellationTokenSource delayCancellationSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (_recoverySyncRoot)
        {
            CancellationTokenSource? previous = _delayCancellationSource;
            _delayCancellationSource = delayCancellationSource;
            previous?.Dispose();
        }

        return delayCancellationSource;
    }

    /// <summary>
    /// 娓呯悊褰撳墠寤惰繜鍙栨秷婧愩€?
    /// </summary>
    /// <param name="delayCancellationSource">寰呮竻鐞嗙殑鍙栨秷婧愩€?/param>
    private void ClearDelayCancellationSource(CancellationTokenSource delayCancellationSource)
    {
        lock (_recoverySyncRoot)
        {
            if (ReferenceEquals(_delayCancellationSource, delayCancellationSource))
            {
                _delayCancellationSource = null;
            }
        }

        delayCancellationSource.Dispose();
    }

    /// <summary>
    /// 鎵ц宸ヤ綔绾挎仮澶嶏紝鍞ら啋杞骞堕獙璇佸鐞嗗櫒鍙В鏋愩€?
    /// </summary>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>鎭㈠缁撴灉鎻忚堪銆?/returns>
    private Task<string> RecoverWorkerAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Exchange(ref _processedOutboxCount, 0);
        lock (_recoverySyncRoot)
        {
            _delayCancellationSource?.Cancel();
        }

        using IServiceScope scope = _scopeFactory.CreateScope();
        _ = scope.ServiceProvider.GetRequiredService<AuditOutboxProcessor>();
        return Task.FromResult("audit outbox worker wake-up requested and processor resolved");
    }

    /// <summary>
    /// 楠岃瘉宸ヤ綔绾挎仮澶嶅悗鐨勫彲鐢ㄦ€с€?
    /// </summary>
    /// <param name="cancellationToken">鍙栨秷浠ょ墝銆?/param>
    /// <returns>鏄惁楠岃瘉鎴愬姛銆?/returns>
    private Task<bool> VerifyWorkerRecoveryAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using IServiceScope scope = _scopeFactory.CreateScope();
        _ = scope.ServiceProvider.GetRequiredService<AuditOutboxProcessor>();
        return Task.FromResult(true);
    }
}
