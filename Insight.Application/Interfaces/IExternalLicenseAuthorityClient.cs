using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 外部许可证授权中心客户端。
/// </summary>
public interface IExternalLicenseAuthorityClient
{
    /// <summary>
    /// 执行外部授权心跳校验。
    /// </summary>
    /// <param name="request">心跳请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>心跳校验结果。</returns>
    Task<ExternalLicenseHeartbeatResponse> ValidateHeartbeatAsync(ExternalLicenseHeartbeatRequest request, CancellationToken cancellationToken = default);
}