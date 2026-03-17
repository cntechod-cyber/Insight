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
    /// 获取全部功能开关状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关名称与启用状态的映射。</returns>
    public Task<IReadOnlyDictionary<string, bool>> GetStatesAsync(CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.GetStatesAsync(cancellationToken);
        }

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.GetStatesAsync(cancellationToken);
    }

    /// <summary>
    /// 获取功能开关状态。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关状态，不存在时返回 null。</returns>
    public Task<bool?> GetStateAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.GetStateAsync(flagName, cancellationToken);
        }

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.GetStateAsync(flagName, cancellationToken);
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

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.IsEnabledAsync(flagName, cancellationToken);
    }

    /// <summary>
    /// 创建功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="enabled">是否启用。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建后的开关状态，已存在时返回 null。</returns>
    public Task<bool?> CreateAsync(string flagName, bool enabled, CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.CreateAsync(flagName, enabled, cancellationToken);
        }

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.CreateAsync(flagName, enabled, cancellationToken);
    }

    /// <summary>
    /// 更新功能开关状态。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="enabled">是否启用。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的开关状态，不存在时返回 null。</returns>
    public Task<bool?> UpdateAsync(string flagName, bool enabled, CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.UpdateAsync(flagName, enabled, cancellationToken);
        }

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.UpdateAsync(flagName, enabled, cancellationToken);
    }

    /// <summary>
    /// 删除功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否删除成功。</returns>
    public Task<bool> DeleteAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (UseRedisProvider() && _redisFeatureFlagService != null)
        {
            return _redisFeatureFlagService.DeleteAsync(flagName, cancellationToken);
        }

        WarnWhenRedisMissing();
        return _memoryFeatureFlagService.DeleteAsync(flagName, cancellationToken);
    }

    private bool UseRedisProvider()
    {
        return string.Equals(_settings.Provider, "Redis", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 当 Redis 功能开关实现缺失时输出警告。
    /// </summary>
    private void WarnWhenRedisMissing()
    {
        if (UseRedisProvider() && _redisFeatureFlagService == null)
        {
            _logger.LogWarning("缓存提供程序配置为 Redis，但未注册 Redis 功能开关实现，已回退到内存开关。");
        }
    }
}



