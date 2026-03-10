namespace Insight.Web.Models;

public sealed class LogoutRequest
{
    public string Token { get; init; } = string.Empty;
}
