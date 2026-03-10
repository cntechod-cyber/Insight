namespace Insight.Web.Models;

public sealed class BatchUserIdsRequest
{
    public IReadOnlyCollection<string> UserIds { get; init; } = Array.Empty<string>();
}
