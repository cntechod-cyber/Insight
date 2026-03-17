using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Commands;

/// <summary>
/// 更新入侵检测策略命令。
/// </summary>
public sealed class UpdateIntrusionDetectionPolicyCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 可信客户端 IP 列表。
    /// </summary>
    public IReadOnlyCollection<string> TrustedClientIps { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 内部扫描器标识列表。
    /// </summary>
    public IReadOnlyCollection<string> InternalScannerTokens { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 允许探测的路径列表。
    /// </summary>
    public IReadOnlyCollection<string> AllowedProbePaths { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 更新人。
    /// </summary>
    public string UpdatedBy { get; init; } = "system";

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Control;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
