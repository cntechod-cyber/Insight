namespace Insight.Shared.Results.Models;

/// <summary>
/// 统一错误对象。
/// </summary>
public sealed class ApiError
{
    /// <summary>
    /// 业务错误码。
    /// </summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// 错误消息。
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// 错误详情列表。
    /// </summary>
    public IReadOnlyList<string>? Details { get; init; }
}
