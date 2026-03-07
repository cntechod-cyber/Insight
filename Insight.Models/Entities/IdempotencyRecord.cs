namespace Insight.Models.Entities;

/// <summary>
/// 幂等记录实体。
/// </summary>
public class IdempotencyRecord : BaseEntity
{
    /// <summary>
    /// 幂等请求键。
    /// </summary>
    public string RequestKey { get; set; } = string.Empty;

    /// <summary>
    /// 响应状态码。
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// 响应内容。
    /// </summary>
    public string ResponsePayload { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }
}
