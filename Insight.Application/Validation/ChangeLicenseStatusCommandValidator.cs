using Insight.Application.Commands;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;
using Insight.Models.Enums;

namespace Insight.Application.Validation;

/// <summary>
/// 许可证状态变更命令验证器。
/// </summary>
public sealed class ChangeLicenseStatusCommandValidator : IValidator<ChangeLicenseStatusCommand>
{
    /// <summary>
    /// 校验许可证状态变更命令。
    /// </summary>
    /// <param name="obj">许可证状态变更命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>验证结果。</returns>
    public Task<IValidationResult> ValidateAsync(ChangeLicenseStatusCommand obj, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(obj);

        ValidationResult result = new();
        if (string.IsNullOrWhiteSpace(obj.LicenseKey))
        {
            result.AddError(new ValidationError(nameof(obj.LicenseKey), "许可证密钥不能为空。"));
        }

        if (string.IsNullOrWhiteSpace(obj.IdempotencyKey))
        {
            result.AddError(new ValidationError(nameof(obj.IdempotencyKey), "幂等键不能为空。"));
        }

        if (obj.Operation == LicenseStatusChangeOperation.Renew && (!obj.RenewDays.HasValue || obj.RenewDays.Value <= 0))
        {
            result.AddError(new ValidationError(nameof(obj.RenewDays), "续期天数必须大于零。"));
        }

        return Task.FromResult<IValidationResult>(result);
    }
}