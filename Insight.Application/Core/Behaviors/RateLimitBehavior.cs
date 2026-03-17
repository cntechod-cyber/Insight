using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 限流行为，控制请求的处理频率防止系统过载。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
public class RateLimitBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出限流行为日志。
    /// </summary>
    private readonly ILogger<RateLimitBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 缓存服务，用于记录限流窗口状态。
    /// </summary>
    private readonly ICacheService? _cacheService;

    /// <summary>
    /// 客户端 IP 访问器，用于构建按 IP 分桶的限流键。
    /// </summary>
    private readonly IClientIpAccessor? _clientIpAccessor;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 分布式锁服务。
    /// </summary>
    private readonly IDistributedLock? _distributedLock;

    /// <summary>
    /// 初始化限流行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    public RateLimitBehavior(ILogger<RateLimitBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
        _timeProvider = SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 初始化限流行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="cacheService">缓存服务。</param>
    public RateLimitBehavior(ILogger<RateLimitBehavior<TRequest, TResponse>> logger, ICacheService cacheService)
    {
        _logger = logger;
        _cacheService = cacheService;
        _timeProvider = SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 初始化限流行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="cacheService">缓存服务。</param>
    /// <param name="clientIpAccessor">客户端 IP 访问器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public RateLimitBehavior(ILogger<RateLimitBehavior<TRequest, TResponse>> logger, ICacheService cacheService, IClientIpAccessor clientIpAccessor, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null)
    {
        _logger = logger;
        _cacheService = cacheService;
        _clientIpAccessor = clientIpAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
    }

    /// <summary>
    /// 初始化限流行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="cacheService">缓存服务。</param>
    /// <param name="clientIpAccessor">客户端 IP 访问器。</param>
    /// <param name="distributedLock">分布式锁服务。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public RateLimitBehavior(ILogger<RateLimitBehavior<TRequest, TResponse>> logger, ICacheService cacheService, IClientIpAccessor clientIpAccessor, IDistributedLock distributedLock, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null)
    {
        _logger = logger;
        _cacheService = cacheService;
        _clientIpAccessor = clientIpAccessor;
        _distributedLock = distributedLock;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，检查请求频率限制。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <param name="next">下一个处理程序的委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的响应结果。</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("RateLimitBehavior running for {RequestType}", typeof(TRequest).Name);
        if (_cacheService != null && request is IRateLimitedRequest rateLimitedRequest)
        {
            if (rateLimitedRequest.MaxRequests <= 0 || rateLimitedRequest.WindowSeconds <= 0)
            {
                throw new Exceptions.ApplicationException("限流参数配置无效。", "RATE_LIMIT_CONFIG_INVALID");
            }

            string rateLimitIdentity = string.IsNullOrWhiteSpace(rateLimitedRequest.RateLimitKey)
                ? "default"
                : rateLimitedRequest.RateLimitKey.Trim();
            string? clientIp = _clientIpAccessor?.ClientIp;
            string ipKey = string.IsNullOrWhiteSpace(clientIp)
                ? "unknown"
                : clientIp.Trim();
            string cacheKey = $"rate-limit:{typeof(TRequest).Name}:{rateLimitIdentity}:ip:{ipKey}";

            if (_distributedLock == null)
            {
                await EnsureRateLimitAsync(cacheKey, rateLimitedRequest, cancellationToken);
            }
            else
            {
                string lockKey = $"rate-limit:lock:{cacheKey}";
                await using IDistributedLockHandle handle = await _distributedLock.AcquireAsync(
                    lockKey,
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromSeconds(2),
                    TimeSpan.FromMilliseconds(50),
                    cancellationToken);
                if (!handle.IsAcquired)
                {
                    await ReportProtectionSignalAsync("rate_limit_lock_contention", "限流锁竞争触发保护评估。", cancellationToken);
                    throw new Exceptions.ApplicationException("请求过于频繁，请稍后重试。", "TOO_MANY_REQUESTS");
                }

                await EnsureRateLimitAsync(cacheKey, rateLimitedRequest, cancellationToken);
            }
        }

        return await next();
    }

    /// <summary>
    /// 检查并更新限流状态。
    /// </summary>
    /// <param name="cacheKey">缓存键。</param>
    /// <param name="rateLimitedRequest">限流请求对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task EnsureRateLimitAsync(string cacheKey, IRateLimitedRequest rateLimitedRequest, CancellationToken cancellationToken)
    {
        RateLimitState? state = await _cacheService!.GetAsync<RateLimitState>(cacheKey, cancellationToken);
        DateTime now = _timeProvider.UtcNow;

        if (state == null || state.WindowStartUtc.AddSeconds(rateLimitedRequest.WindowSeconds) <= now)
        {
            state = new RateLimitState(1, now);
        }
        else
        {
            if (state.Count >= rateLimitedRequest.MaxRequests)
            {
                await ReportProtectionSignalAsync("rate_limit_exceeded", "请求频率超过限流阈值。", cancellationToken);
                throw new Exceptions.ApplicationException("请求过于频繁，请稍后重试。", "TOO_MANY_REQUESTS");
            }

            state = state with { Count = state.Count + 1 };
        }

        await _cacheService.SetAsync(
            cacheKey,
            state,
            TimeSpan.FromSeconds(rateLimitedRequest.WindowSeconds),
            cancellationToken);
    }

    /// <summary>
    /// 上报限流相关的系统保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">信号原因。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "rate-limit",
                signalName,
                reason,
                global::Insight.Models.Enums.SystemProtectionMode.ReadOnlyDegraded,
                3,
                _timeProvider.UtcNow),
            cancellationToken);
    }
}
