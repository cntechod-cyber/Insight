using Insight.Application.Core.Validation.Interfaces;
using Insight.Application.Core.Validation.Models;

namespace Insight.Application.Core.Validation.Abstracts;

/// <summary>
/// 验证规则基类，提供验证规则的默认实现。
/// </summary>
/// <typeparam name="T">被验证对象的类型</typeparam>
public abstract class BaseValidationRule<T> : IValidationRule<T>
{
    /// <summary>
    /// 验证规则名称。
    /// </summary>
    public abstract string RuleName { get; }

    /// <summary>
    /// 异步执行验证规则。
    /// </summary>
    /// <param name="obj">被验证的对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>验证结果</returns>
    public async Task<IValidationResult> ValidateAsync(T obj, CancellationToken cancellationToken = default)
    {
        var result = new ValidationResult();
        await ExecuteAsync(obj, result, cancellationToken);
        return result;
    }

    /// <summary>
    /// 执行验证规则的具体逻辑（由子类实现）。
    /// </summary>
    /// <param name="obj">被验证的对象</param>
    /// <param name="result">验证结果</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    protected abstract Task ExecuteAsync(T obj, IValidationResult result, CancellationToken cancellationToken);
}


