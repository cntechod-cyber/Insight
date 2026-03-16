namespace Insight.Web.Models;

/// <summary>
/// 许可证令牌检查请求。
/// </summary>
public sealed class InspectLicenseTokenRequest
{
    /// <summary>
    /// 许可证令牌。
    /// </summary>
    public string LicenseToken { get; init; } = string.Empty;
}