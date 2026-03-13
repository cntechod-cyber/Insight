using Insight.Application.Interfaces;
using Insight.Models.Enums;

namespace Insight.Application.Commands;

/// <summary>
/// 改变许可证状态命令。
/// 用于改变许可证的状态，如降级、锁定、恢复、续期等。
/// 服务器硬件指纹验证由服务端通过 IServerHardwareDetector 检测获取，无需客户端提交。
/// </summary>
public sealed class ChangeLicenseStatusCommand : BaseCommand, IAuthenticatedRequest, IAuthorizedRequest, IHardwareGuardedRequest, IRateLimitedRequest, IIdempotentRequest
{
    /// <summary>
    /// 获取或设置许可证密钥。
    /// </summary>
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>
    /// 获取或设置状态改变操作。
    /// </summary>
    public LicenseStatusChangeOperation Operation { get; init; }

    /// <summary>
    /// 获取或设置续期天数（仅用于 Renew 操作）。
    /// </summary>
    public int? RenewDays { get; init; }

    /// <summary>
    /// 获取或设置改变原因（用于日志和审计）。
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// 获取或设置幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>
    /// 获取或设置改变者身份（管理员用户）。
    /// </summary>
    public string? ChangedBy { get; init; }

    /// <summary>
    /// 获取或设置是否需要硬件验证。
    /// 状态改变操作需要验证服务器硬件与许可证绑定的硬件是否一致，防止许可证被转移到其他服务器。
    /// </summary>
    public bool RequireHardwareValidation => true;

    /// <summary>
    /// 获取或设置是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;

    /// <summary>
    /// 获取或设置是否要求授权。
    /// </summary>
    public bool RequireAuthorization => true;

    /// <summary>
    /// 获取执行此命令所需的角色集合。
    /// </summary>
    public IReadOnlyCollection<string> RequiredRoles => new[] { "Admin", "LicenseManager" };

    /// <summary>
    /// 获取或设置速率限制配置。
    /// </summary>
    public string RateLimitKey => $"change-license-status:{LicenseKey}";

    /// <summary>
    /// 获取时间窗口内允许的最大请求数。
    /// </summary>
    public int MaxRequests => 20;

    /// <summary>
    /// 获取限流时间窗口（秒）。
    /// </summary>
    public int WindowSeconds => 60;

    /// <summary>
    /// 获取幂等结果缓存时长（秒）。
    /// </summary>
    public int ExpirationSeconds => 300;

    /// <summary>
    /// 获取命令ID，用于幂等性处理。
    /// </summary>
    public Guid CommandId { get; init; } = Guid.NewGuid();
}

/// <summary>
/// 改变许可证状态的结果。
/// </summary>
public class ChangeLicenseStatusResult
{
    /// <summary>
    /// 获取或设置是否操作成功。
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 获取或设置操作后的许可证最新状态。
    /// </summary>
    public LicenseStatus NewStatus { get; set; }

    /// <summary>
    /// 获取或设置结果消息。
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 获取或设置改变完成时间（UTC）。
    /// </summary>
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
