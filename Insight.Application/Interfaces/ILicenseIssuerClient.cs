using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 开发商许可证签发服务客户端。
/// </summary>
public interface ILicenseIssuerClient
{
    /// <summary>
    /// 在线请求签发许可证。
    /// </summary>
    /// <param name="request">签发请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>签发调用结果。</returns>
    Task<LicenseIssuerIssueResult> IssueAsync(LicenseIssuerIssueRequest request, CancellationToken cancellationToken = default);
}