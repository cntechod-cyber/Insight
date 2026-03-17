using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Commands;

/// <summary>
/// 系统恢复命令。
/// 服务器硬件指纹验证由服务端通过 IServerHardwareDetector 检测获取，无需客户端提交。
/// </summary>
public sealed class RecoverSystemCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRateLimitedRequest, IIdempotentRequest, ISystemProtectionAwareRequest, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 管理员密钥。
    /// </summary>
    public string AdminKey { get; init; } = string.Empty;

    /// <summary>
    /// 恢复操作令牌。
    /// </summary>
    public string RecoveryToken { get; init; } = string.Empty;

    /// <summary>
    /// 幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => false;

    /// <summary>
    /// 执行该命令所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = Array.Empty<string>();

    /// <summary>
    /// 限流键。
    /// </summary>
    public string RateLimitKey => "system-recover";

    /// <summary>
    /// 时间窗口内最大请求数。
    /// </summary>
    public int MaxRequests => 10;

    /// <summary>
    /// 限流窗口秒数。
    /// </summary>
    public int WindowSeconds => 60;

    /// <summary>
    /// 幂等缓存时长（秒）。
    /// </summary>
    public int ExpirationSeconds => 300;

    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Recovery;

    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
