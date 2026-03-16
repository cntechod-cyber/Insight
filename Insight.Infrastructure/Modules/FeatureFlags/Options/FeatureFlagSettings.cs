namespace Insight.Infrastructure.Modules.FeatureFlags.Options;

/// <summary>
/// 功能开关设置。
/// </summary>
public class FeatureFlagSettings
{
    /// <summary>
    /// 默认功能开关集合。
    /// </summary>
    public Dictionary<string, bool> Defaults { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}


