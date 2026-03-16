using Insight.Application.Commands;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;

namespace Insight.Application.Validation;

/// <summary>
/// 授权激活命令验证器。
/// </summary>
public sealed class ActivateLicenseCommandValidator : IValidator<ActivateLicenseCommand>
{
    /// <summary>
    /// 校验授权激活命令。
    /// </summary>
    /// <param name="obj">授权激活命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>验证结果。</returns>
    public Task<IValidationResult> ValidateAsync(ActivateLicenseCommand obj, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(obj);

        ValidationResult result = new();
        if (string.IsNullOrWhiteSpace(obj.IdempotencyKey))
        {
            result.AddError(new ValidationError(nameof(obj.IdempotencyKey), "幂等键不能为空。"));
        }

        bool hasToken = !string.IsNullOrWhiteSpace(obj.LicenseToken);
        if (!hasToken && string.IsNullOrWhiteSpace(obj.LicenseKey))
        {
            result.AddError(new ValidationError(nameof(obj.LicenseKey), "许可证密钥不能为空。"));
        }

        bool hasPayload = !string.IsNullOrWhiteSpace(obj.CertificatePayload);
        bool hasSignature = !string.IsNullOrWhiteSpace(obj.CertificateSignature);
        if (hasPayload != hasSignature)
        {
            result.AddError(new ValidationError(nameof(obj.CertificatePayload), "许可证证书载荷与签名必须同时提供。"));
        }

        return Task.FromResult<IValidationResult>(result);
    }
}