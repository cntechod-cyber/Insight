namespace Insight.Web.Models;

/// <summary>
/// 系统恢复接口请求模型。
/// </summary>
public sealed class RecoverSystemRequest
{
    /// <summary>
    /// 恢复令牌。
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
}
