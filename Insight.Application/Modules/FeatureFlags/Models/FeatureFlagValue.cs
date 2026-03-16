namespace Insight.Application.Modules.FeatureFlags.Models;

/// <summary>
/// 功能开关值模型。
/// </summary>
/// <param name="flagName">功能开关名称。</param>
/// <param name="enabled">是否启用。</param>
/// <param name="checkedAtUtc">查询时间（UTC）。</param>
public sealed record FeatureFlagValue(string FlagName, bool Enabled, DateTime CheckedAtUtc);


