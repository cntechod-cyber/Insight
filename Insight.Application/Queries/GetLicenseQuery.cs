using Insight.Application.Interfaces;

namespace Insight.Application.Queries;

/// <summary>
/// 授权查询请求模型。
/// </summary>
public sealed class GetLicenseQuery : BaseQuery, IAuthenticatedRequest
{
    /// <summary>
    /// 授权密钥。
    /// </summary>
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>
    /// 是否要求认证。
    /// </summary>
    public bool RequireAuthentication => true;
}
