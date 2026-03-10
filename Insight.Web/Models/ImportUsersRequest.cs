namespace Insight.Web.Models;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class ImportUsersRequest
{
    /// <summary>
    /// 方法定义。
    /// </summary>
    public IReadOnlyCollection<ImportUserItemRequest> Users { get; init; } = Array.Empty<ImportUserItemRequest>();
}
