using Insight.Application.Interfaces;

namespace Insight.Application.Commands;

/// <summary>
/// 重建服务器硬件基线命令。
/// </summary>
public sealed class RebuildServerHardwareBaselineCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest
{
    /// <summary>
    /// 变更原因。
    /// </summary>
    public string Reason { get; init; } = "manual baseline rebuild";

    /// <summary>
    /// 操作人。
    /// </summary>
    public string? ChangedBy { get; init; }

    /// <summary>
    /// 幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };
}