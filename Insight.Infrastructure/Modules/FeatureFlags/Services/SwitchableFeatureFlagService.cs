using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.FeatureFlags.Services;

/// <summary>
/// 可切换功能开关适配服务。
/// </summary>
public class SwitchableFeatureFlagService : IFeatureFlagService
{
    /// <summary>
    /// 内存功能开关服务。
    /// </summary>
    private readonly InMemoryFeatureFlagService _memoryFeatureFlagService;

    /// <summary>
    /// Redis 功能开关服务。
    /// </summary>
    private readonly IRedisFeatureFlagService? _redisFeatureFlagService;

    /// <summary>
    /// 缓存提供程序设置。
    /// </summary>
    private readonly CachingProviderSettings _settings;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SwitchableFeatureFlagService> _logger;

    /// <summary>
    /// 初始化可切换功能开关适配服务实例。
    /// </summary>
    /// <param name="memoryFeatureFlagService">内存功能开关服务。</param>
    /// <param name="settings">缓存提供程序设置。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="redisFeatureFlagService">Redis 功能开关服务。</param>
    public SwitchableFeatureFlagService(InMemoryFeatureFlagService memoryFeatureFlagService, CachingProviderSettings settings, ILogger<SwitchableFeatureFlagService> logger, IRedisFeatureFlagService? redisFeatureFlagService = null)
    {
        _memoryFeatureFlagService = memoryFeatureFlagService ?? throw new ArgumentNullException(nameof(memoryFeatureFlagService));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _redisFeatureFlagService = redisFeatureFlagService;
    }

    /// <summary>
    /// 判断功能开关是否开启。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否开启。</returns>
    public Task<bool> IsEnabledAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.IsEnabledAsync(flagName, cancellationToken);
        }

        if (UseRedisProvider() && _redisFeatureFlagService == null)
        {
            _logger.LogWarning("缓存提供程序配置为 Redis，但未注册 Redis 功能开关实现，已回退到内存开关。");
        }

        return _memoryFeatureFlagService.IsEnabledAsync(flagName, cancellationToken);
    }

    private bool UseRedisProvider()
    {
        return string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase);
    }
}



