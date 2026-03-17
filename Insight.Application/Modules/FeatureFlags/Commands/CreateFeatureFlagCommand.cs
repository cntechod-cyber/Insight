using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.FeatureFlags.Commands;

/// <summary>
/// 创建功能开关命令。
/// </summary>
public sealed class CreateFeatureFlagCommand : BaseCommand, IAuthenticatedRequest
{
    /// <summary>
    /// 功能开关名称。
    /// </summary>
    public string FlagName { get; init; } = string.Empty;

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;
}
