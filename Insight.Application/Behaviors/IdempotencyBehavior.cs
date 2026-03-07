using Insight.Application.Interfaces;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors
{
    /// <summary>
    /// 幂等性行为，确保相同请求只会被处理一次。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 日志记录器，用于输出幂等性检查行为日志。
        /// </summary>
        private readonly ILogger<IdempotencyBehavior<TRequest, TResponse>> _logger;

        /// <summary>
        /// 缓存服务，用于存储幂等执行结果。
        /// </summary>
        private readonly ICacheService? _cacheService;

        /// <summary>
        /// 分布式锁服务，用于协调并发请求。
        /// </summary>
        private readonly IDistributedLock? _distributedLock;

        /// <summary>
        /// 初始化幂等性行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public IdempotencyBehavior(ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 初始化幂等性行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="cacheService">缓存服务</param>
        public IdempotencyBehavior(ILogger<IdempotencyBehavior<TRequest, TResponse>> logger, ICacheService cacheService)
        {
            _logger = logger;
            _cacheService = cacheService;
        }

        /// <summary>
        /// 初始化幂等性行为实例。
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="cacheService">缓存服务</param>
        /// <param name="distributedLock">分布式锁服务</param>
        public IdempotencyBehavior(
            ILogger<IdempotencyBehavior<TRequest, TResponse>> logger,
            ICacheService cacheService,
            IDistributedLock distributedLock)
        {
            _logger = logger;
            _cacheService = cacheService;
            _distributedLock = distributedLock;
        }

        /// <summary>
        /// 异步处理请求或调用下一个处理程序，检查幂等性键。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _logger.LogDebug("IdempotencyBehavior running for {RequestType}", typeof(TRequest).Name);
            if (_cacheService == null || request is not IIdempotentRequest idempotentRequest)
            {
                return await next();
            }

            if (string.IsNullOrWhiteSpace(idempotentRequest.IdempotencyKey))
            {
                throw new Exceptions.ApplicationException("幂等键不能为空。", "IDEMPOTENCY_KEY_REQUIRED");
            }

            if (idempotentRequest.ExpirationSeconds <= 0)
            {
                throw new Exceptions.ApplicationException("幂等缓存时长配置无效。", "IDEMPOTENCY_CONFIG_INVALID");
            }

            string responseKey = $"idempotency:response:{typeof(TRequest).Name}:{idempotentRequest.IdempotencyKey}";
            string lockKey = $"idempotency:lock:{typeof(TRequest).Name}:{idempotentRequest.IdempotencyKey}";
            TResponse? existingResponse = await _cacheService.GetAsync<TResponse>(responseKey, cancellationToken);

            if (existingResponse != null)
            {
                return existingResponse;
            }

            if (_distributedLock == null)
            {
                bool lockExists = await _cacheService.ExistsAsync(lockKey, cancellationToken);
                if (lockExists)
                {
                    throw new Exceptions.ApplicationException("请求正在处理中，请勿重复提交。", "IDEMPOTENCY_IN_PROGRESS");
                }

                await _cacheService.SetAsync(lockKey, true, TimeSpan.FromSeconds(30), cancellationToken);
                try
                {
                    TResponse response = await next();
                    await _cacheService.SetAsync(
                        responseKey,
                        response,
                        TimeSpan.FromSeconds(idempotentRequest.ExpirationSeconds),
                        cancellationToken);

                    return response;
                }
                finally
                {
                    await _cacheService.RemoveAsync(lockKey, cancellationToken);
                }
            }

            await using IDistributedLockHandle handle = await _distributedLock.AcquireAsync(
                lockKey,
                TimeSpan.FromSeconds(30),
                TimeSpan.FromSeconds(2),
                TimeSpan.FromMilliseconds(100),
                cancellationToken);

            if (!handle.IsAcquired)
            {
                throw new Exceptions.ApplicationException("请求正在处理中，请勿重复提交。", "IDEMPOTENCY_IN_PROGRESS");
            }

            TResponse? lockedExistingResponse = await _cacheService.GetAsync<TResponse>(responseKey, cancellationToken);
            if (lockedExistingResponse != null)
            {
                return lockedExistingResponse;
            }

            TResponse lockedResponse = await next();
            await _cacheService.SetAsync(
                responseKey,
                lockedResponse,
                TimeSpan.FromSeconds(idempotentRequest.ExpirationSeconds),
                cancellationToken);

            return lockedResponse;
        }
    }
}
