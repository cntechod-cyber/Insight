using Insight.Application.Interfaces;

namespace Insight.Application.Commands;

/// <summary>
/// 授权激活命令。
/// 用于将许可证激活并绑定到目标服务器。
/// </summary>
public sealed class ActivateLicenseCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IRateLimitedRequest, IIdempotentRequest, IHardwareGuardedRequest
{
    /// <summary>
    /// 授权码。
    /// </summary>
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>
    /// 部署服务的服务器硬件指纹。
    /// 许可证将绑定到该服务器指纹，防止许可证被转移到其他服务器使用。
    /// </summary>
    public string HardwareFingerprint { get; init; } = string.Empty;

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
    public IReadOnlyCollection<string> RequiredRoles { get; } = new[] { "admin", "operator" };

    /// <summary>
    /// 限流键。
    /// </summary>
    public string RateLimitKey => "license-activate";

    /// <summary>
    /// 时间窗口内最大请求数。
    /// </summary>
    public int MaxRequests => 20;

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
