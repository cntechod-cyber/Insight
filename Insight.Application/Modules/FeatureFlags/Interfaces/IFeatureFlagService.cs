namespace Insight.Application.Modules.FeatureFlags.Interfaces;

/// <summary>
/// 功能开关服务接口。
/// </summary>
public interface IFeatureFlagService
{
    /// <summary>
    /// 判断功能开关是否开启。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否开启。</returns>
    Task<bool> IsEnabledAsync(string flagName, CancellationToken cancellationToken = default);
}


