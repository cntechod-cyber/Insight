using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.FeatureFlags.Commands;

/// <summary>
/// 删除功能开关命令。
/// </summary>
public sealed class DeleteFeatureFlagCommand : BaseCommand, IAuthenticatedRequest
{
    /// <summary>
    /// 功能开关名称。
    /// </summary>
    public string FlagName { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;
}
