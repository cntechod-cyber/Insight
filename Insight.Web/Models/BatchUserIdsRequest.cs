namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class BatchUserIdsRequest
{
    /// <summary>
    /// 方法定义。
    /// </summary>
    public IReadOnlyCollection<string> UserIds { get; init; } = Array.Empty<string>();
}
