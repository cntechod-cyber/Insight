using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 许可证授权能力守卫接口。
/// </summary>
public interface ILicenseEntitlementGuard
{
    /// <summary>
    /// 按权限需求检查当前许可证是否允许访问。
    /// </summary>
    /// <param name="requiredPermissions">请求要求的权限集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权能力校验结果。</returns>
    Task<LicenseEntitlementCheckResult> CheckAsync(IReadOnlyCollection<string> requiredPermissions, CancellationToken cancellationToken = default);
}
