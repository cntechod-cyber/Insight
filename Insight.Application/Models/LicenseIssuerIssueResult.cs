namespace Insight.Application.Models;

/// <summary>
/// 在线签发调用结果。
/// </summary>
public sealed class LicenseIssuerIssueResult
{
    /// <summary>
    /// 是否调用成功。
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 错误代码。
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// 错误消息。
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 签发响应。
    /// </summary>
    public LicenseIssuerIssueResponse? Response { get; set; }
}