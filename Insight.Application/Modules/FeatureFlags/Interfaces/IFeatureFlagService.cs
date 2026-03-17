namespace Insight.Application.Modules.FeatureFlags.Interfaces;

/// <summary>
/// 功能开关服务接口。
/// </summary>
public interface IFeatureFlagService
{
    /// <summary>
    /// 获取全部功能开关状态快照。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关名称与启用状态的映射。</returns>
    Task<IReadOnlyDictionary<string, bool>> GetStatesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取功能开关状态。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>功能开关状态，不存在时返回 null。</returns>
    Task<bool?> GetStateAsync(string flagName, CancellationToken cancellationToken = default);

    /// <summary>
    /// 判断功能开关是否开启。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否开启。</returns>
    Task<bool> IsEnabledAsync(string flagName, CancellationToken cancellationToken = default);

    /// <summary>
    /// 创建功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="enabled">是否启用。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建后的开关状态，已存在时返回 null。</returns>
    Task<bool?> CreateAsync(string flagName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// 更新功能开关状态。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="enabled">是否启用。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新后的开关状态，不存在时返回 null。</returns>
    Task<bool?> UpdateAsync(string flagName, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除功能开关。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否删除成功。</returns>
    Task<bool> DeleteAsync(string flagName, CancellationToken cancellationToken = default);
}


