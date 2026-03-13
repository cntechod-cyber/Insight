namespace Insight.Web.Models;

/// <summary>
/// 重建服务器硬件基线请求模型。
/// </summary>
public sealed class RebuildServerHardwareBaselineRequest
{
    /// <summary>
    /// 变更原因。
    /// </summary>
    public string Reason { get; init; } = "manual baseline rebuild";

    /// <summary>
    /// 变更执行人。
    /// </summary>
    public string? ChangedBy { get; init; }

    /// <summary>
    /// 幂等键。
    /// </summary>
    public string IdempotencyKey { get; init; } = string.Empty;
}