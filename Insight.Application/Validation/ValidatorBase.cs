namespace Insight.Application.Validation;

using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;

/// <summary>
/// 验证器基类，提供验证规则的组合和执行。
/// </summary>
/// <typeparam name="T">被验证对象的类型</typeparam>
public abstract class ValidatorBase<T> : IValidator<T>
{
    /// <summary>
    /// 验证规则列表。
    /// </summary>
    private readonly List<IValidationRule<T>> _rules = new();

    /// <summary>
    /// 注册验证规则。
    /// </summary>
    /// <param name="rule">要添加的验证规则</param>
    protected void AddRule(IValidationRule<T> rule)
    {
        if (rule == null)
        {
            throw new ArgumentNullException(nameof(rule));
        }

        _rules.Add(rule);
    }

    /// <summary>
    /// 异步验证对象，执行所有已注册的规则。
    /// </summary>
    /// <param name="obj">被验证的对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>合并所有规则结果的验证结果</returns>
    public async Task<IValidationResult> ValidateAsync(T obj, CancellationToken cancellationToken = default)
    {
        if (obj == null)
        {
            throw new ArgumentNullException(nameof(obj));
        }

        var finalResult = new ValidationResult();

        foreach (var rule in _rules)
        {
            var ruleResult = await rule.ValidateAsync(obj, cancellationToken);

            foreach (var error in ruleResult.Errors)
            {
                finalResult.AddError(error);
            }
        }

        return finalResult;
    }
}
