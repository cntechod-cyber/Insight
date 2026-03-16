using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Validation.Interfaces;
using Insight.Application.Core.Validation.Models;

namespace Insight.Application.Modules.SystemManagement.Validation;

/// <summary>
/// 系统恢复命令验证器。
/// </summary>
public sealed class RecoverSystemCommandValidator : IValidator<RecoverSystemCommand>
{
    /// <summary>
    /// 校验系统恢复命令。
    /// </summary>
    /// <param name="obj">系统恢复命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>验证结果。</returns>
    public Task<IValidationResult> ValidateAsync(RecoverSystemCommand obj, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(obj);

        ValidationResult result = new();
        if (string.IsNullOrWhiteSpace(obj.AdminKey))
        {
            result.AddError(new ValidationError(nameof(obj.AdminKey), "管理员密钥不能为空。"));
        }

        if (string.IsNullOrWhiteSpace(obj.RecoveryToken))
        {
            result.AddError(new ValidationError(nameof(obj.RecoveryToken), "恢复令牌不能为空。"));
        }
        else if (!InputFormatValidator.IsValidRecoveryToken(obj.RecoveryToken))
        {
            result.AddError(new ValidationError(nameof(obj.RecoveryToken), "恢复令牌格式无效。"));
        }

        if (string.IsNullOrWhiteSpace(obj.IdempotencyKey))
        {
            result.AddError(new ValidationError(nameof(obj.IdempotencyKey), "幂等键不能为空。"));
        }

        return Task.FromResult<IValidationResult>(result);
    }
}


