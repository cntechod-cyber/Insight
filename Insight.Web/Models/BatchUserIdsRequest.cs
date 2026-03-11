namespace Insight.Web.Models;

/// <summary>
/// 批量用户标识请求。
/// </summary>
public sealed class BatchUserIdsRequest
{
    /// <summary>
    /// 用户标识列表。
    /// </summary>
    public IReadOnlyCollection<string> UserIds { get; init; } = Array.Empty<string>();
}
