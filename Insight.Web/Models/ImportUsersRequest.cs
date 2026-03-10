namespace Insight.Web.Models;

public sealed class ImportUsersRequest
{
    public IReadOnlyCollection<ImportUserItemRequest> Users { get; init; } = Array.Empty<ImportUserItemRequest>();
}
