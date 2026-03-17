namespace Insight.Web.Modules.FeatureFlags.Requests;

/// <summary>
/// 创建功能开关请求。
/// </summary>
public sealed class CreateFeatureFlagRequest
{
    /// <summary>
    /// 功能开关名称。
    /// </summary>
    public string FlagName { get; init; } = string.Empty;

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool Enabled { get; init; }
}
