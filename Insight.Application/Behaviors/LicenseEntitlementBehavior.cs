using Insight.Application.Interfaces;
using Insight.Application.Models;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors;

/// <summary>
/// 许可证授权能力管道行为。
/// </summary>
/// <typeparam name="TRequest">请求类型。</typeparam>
/// <typeparam name="TResponse">响应类型。</typeparam>
public sealed class LicenseEntitlementBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<LicenseEntitlementBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 许可证授权能力守卫。
    /// </summary>
    private readonly ILicenseEntitlementGuard? _licenseEntitlementGuard;

    /// <summary>
    /// 初始化许可证授权能力管道行为实例。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="licenseEntitlementGuard">许可证授权能力守卫。</param>
    public LicenseEntitlementBehavior(
        ILogger<LicenseEntitlementBehavior<TRequest, TResponse>> logger,
        ILicenseEntitlementGuard? licenseEntitlementGuard = null)
    {
        _logger = logger;
        _licenseEntitlementGuard = licenseEntitlementGuard;
    }

    /// <summary>
    /// 执行许可证授权能力校验并继续处理请求。
    /// </summary>
    /// <param name="request">当前请求。</param>
    /// <param name="next">后续处理委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("LicenseEntitlementBehavior running for {RequestType}", typeof(TRequest).Name);
        if (request is IRequiredPermissionRequest requiredPermissionRequest &&
            requiredPermissionRequest.RequiredPermissions.Count > 0 &&
            _licenseEntitlementGuard != null)
        {
            LicenseEntitlementCheckResult checkResult = await _licenseEntitlementGuard.CheckAsync(requiredPermissionRequest.RequiredPermissions, cancellationToken);
            if (!checkResult.IsAllowed)
            {
                throw new Exceptions.ApplicationException(
                    checkResult.ErrorMessage ?? "许可证授权能力不足。",
                    checkResult.ErrorCode ?? "LICENSE_ENTITLEMENT_DENIED");
            }
        }

        return await next();
    }
}
