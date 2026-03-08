using Insight.Application.Commands;
using Insight.Application.Queries;
using Insight.Web.Models;

namespace Insight.Web.Extensions;

/// <summary>
/// 请求模型映射扩展方法。
/// </summary>
public static class RequestMappingExtensions
{
    /// <summary>
    /// 将授权激活请求模型转换为授权激活命令。
    /// </summary>
    /// <param name="request">授权激活请求模型。</param>
    /// <returns>授权激活命令。</returns>
    public static ActivateLicenseCommand ToCommand(this ActivateLicenseRequest request)
    {
        return new ActivateLicenseCommand
        {
            LicenseKey = request.LicenseKey,
            HardwareFingerprint = request.HardwareFingerprint,
            IdempotencyKey = request.IdempotencyKey
        };
    }

    /// <summary>
    /// 将系统恢复请求模型转换为系统恢复命令。
    /// </summary>
    /// <param name="request">系统恢复请求模型。</param>
    /// <returns>系统恢复命令。</returns>
    public static RecoverSystemCommand ToCommand(this RecoverSystemRequest request)
    {
        return new RecoverSystemCommand
        {
            AdminKey = request.AdminKey,
            RecoveryToken = request.RecoveryToken,
            IdempotencyKey = request.IdempotencyKey,
            HardwareFingerprint = request.HardwareFingerprint
        };
    }

    /// <summary>
    /// 将授权密钥转换为授权查询模型。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <returns>授权查询模型。</returns>
    public static GetLicenseQuery ToGetLicenseQuery(this string licenseKey)
    {
        return new GetLicenseQuery
        {
            LicenseKey = licenseKey
        };
    }

    /// <summary>
    /// 将功能开关名称转换为功能开关查询模型。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <returns>功能开关查询模型。</returns>
    public static GetFeatureFlagQuery ToGetFeatureFlagQuery(this string flagName)
    {
        return new GetFeatureFlagQuery
        {
            FlagName = flagName
        };
    }
}
