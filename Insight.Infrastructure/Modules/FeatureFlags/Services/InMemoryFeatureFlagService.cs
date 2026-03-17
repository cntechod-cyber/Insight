using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.FeatureFlags.Services;

/// <summary>
/// 内存功能开关服务实现。
/// </summary>
public class InMemoryFeatureFlagService : IFeatureFlagService
{
    /// <summary>
    /// 功能开关设置。
    /// </summary>
    private readonly FeatureFlagSettings _settings;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<InMemoryFeatureFlagService> _logger;

    /// <summary>
    /// 初始化内存功能开关服务实例。
    /// </summary>
    /// <param name="settings">功能开关设置。</param>
    /// <param name="logger">日志记录器。</param>
    public InMemoryFeatureFlagService(FeatureFlagSettings settings, ILogger<InMemoryFeatureFlagService> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 获取全部功能开关状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关名称与启用状态的映射。</returns>
    public Task<IReadOnlyDictionary<string, bool>> GetStatesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Dictionary<string, bool> snapshot;
        lock (_settings.Defaults)
        {
            snapshot = _settings.Defaults
                .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(item => item.Key, item => item.Value, StringComparer.OrdinalIgnoreCase);
        }

        return Task.FromResult<IReadOnlyDictionary<string, bool>>(snapshot);
    }

    /// <summary>
    /// 获取功能开关状态。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关状态，不存在时返回 null。</returns>
    public Task<bool?> GetStateAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(flagName))
        {
            return Task.FromResult<bool?>(null);
        }

        string normalizedName = flagName.Trim();
        bool exists = _settings.Defaults.TryGetValue(normalizedName, out bool enabled);
        _logger.LogDebug("读取功能开关 {FlagName}，存在={Exists}，启用={Enabled}", normalizedName, exists, enabled);
        return Task.FromResult(exists ? enabled : (bool?)null);
    }

    /// <summary>
    /// 判断功能开关是否开启。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否开启。</returns>
    public Task<bool> IsEnabledAsync(string flagName, CancellationToken cancellationToken = default)
    {
        return GetEnabledValueAsync(flagName, cancellationToken);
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
        if (string.IsNullOrWhiteSpace(flagName))
        {
            return Task.FromResult<bool?>(null);
        }

        string normalizedName = flagName.Trim();
        lock (_settings.Defaults)
        {
            if (_settings.Defaults.ContainsKey(normalizedName))
            {
                return Task.FromResult<bool?>(null);
            }

            _settings.Defaults[normalizedName] = enabled;
        }

        _logger.LogInformation("已创建功能开关 {FlagName}，启用={Enabled}", normalizedName, enabled);
        return Task.FromResult<bool?>(enabled);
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
        if (string.IsNullOrWhiteSpace(flagName))
        {
            return Task.FromResult<bool?>(null);
        }

        string normalizedName = flagName.Trim();
        lock (_settings.Defaults)
        {
            if (!_settings.Defaults.ContainsKey(normalizedName))
            {
                return Task.FromResult<bool?>(null);
            }

            _settings.Defaults[normalizedName] = enabled;
        }

        _logger.LogInformation("已更新功能开关 {FlagName}，启用={Enabled}", normalizedName, enabled);
        return Task.FromResult<bool?>(enabled);
    }

    /// <summary>
    /// 删除功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否删除成功。</returns>
    public Task<bool> DeleteAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(flagName))
        {
            return Task.FromResult(false);
        }

        string normalizedName = flagName.Trim();
        bool removed;
        lock (_settings.Defaults)
        {
            removed = _settings.Defaults.Remove(normalizedName);
        }

        if (removed)
        {
            _logger.LogInformation("已删除功能开关 {FlagName}", normalizedName);
        }

        return Task.FromResult(removed);
    }

    /// <summary>
    /// 获取功能开关是否已启用。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否启用。</returns>
    private async Task<bool> GetEnabledValueAsync(string flagName, CancellationToken cancellationToken)
    {
        bool? state = await GetStateAsync(flagName, cancellationToken);
        return state == true;
    }
}



