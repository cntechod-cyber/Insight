namespace Insight.Web.Modules.FeatureFlags.Requests;

/// <summary>
/// 更新功能开关请求。
/// </summary>
public sealed class UpdateFeatureFlagRequest
{
    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool Enabled { get; init; }
}
