using Insight.Application.Interfaces;

namespace Insight.Application.Commands;

/// <summary>
/// 系统恢复命令。
/// </summary>
public sealed class RecoverSystemCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRateLimitedRequest, IIdempotentRequest, IHardwareGuardedRequest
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
    /// 硬件指纹。
    /// </summary>
    public string HardwareFingerprint { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 执行该命令所需角色。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin" };

    /// <summary>
    /// 限流键。
    /// </summary>
    public string RateLimitKey => $"system-recover:{HardwareFingerprint}";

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
    /// 是否要求硬件校验。
    /// </summary>
    public bool RequireHardwareValidation => true;
}
