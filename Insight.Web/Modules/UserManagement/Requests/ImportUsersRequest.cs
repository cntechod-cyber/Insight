namespace Insight.Web.Modules.UserManagement.Requests;

/// <summary>
/// 导入用户请求。
/// </summary>
public sealed class ImportUsersRequest
{
    /// <summary>
    /// 导入用户明细列表。
    /// </summary>
    public IReadOnlyCollection<ImportUserItemRequest> Users { get; init; } = Array.Empty<ImportUserItemRequest>();
}


