using Insight.Application.Core.Validation.Interfaces;
using Insight.Application.Core.Validation.Models;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 失败场景测试校验器，始终返回包含错误的校验结果。
/// </summary>
internal sealed class FailedTestRequestValidator : IValidator<TestRequest>
{
    /// <summary>
    /// 异步执行校验并返回预置失败结果。
    /// </summary>
    /// <param name="obj">待校验请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含错误信息的校验结果。</returns>
    public Task<IValidationResult> ValidateAsync(TestRequest obj, CancellationToken cancellationToken = default)
    {
        ValidationResult result = new();
        result.AddError(new ValidationError("name", "name invalid"));
        return Task.FromResult<IValidationResult>(result);
    }
}


