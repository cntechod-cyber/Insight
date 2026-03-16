using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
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
    /// 判断功能开关是否开启。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否开启。</returns>
    public Task<bool> IsEnabledAsync(string flagName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(flagName))
        {
            return Task.FromResult(false);
        }

        string normalizedName = flagName.Trim();
        bool exists = _settings.Defaults.TryGetValue(normalizedName, out bool enabled);
        _logger.LogDebug("查询功能开关 {FlagName}，存在={Exists}，启用={Enabled}", normalizedName, exists, enabled);
        return Task.FromResult(exists && enabled);
    }
}



