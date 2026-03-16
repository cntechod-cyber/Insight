namespace Insight.Application.Core.Validation.Interfaces;

/// <summary>
/// 验证规则接口，定义单个验证规则的结构。
/// </summary>
/// <typeparam name="T">被验证对象的类型</typeparam>
public interface IValidationRule<in T>
{
    /// <summary>
    /// 验证规则名称。
    /// </summary>
    string RuleName { get; }

    /// <summary>
    /// 异步执行验证规则。
    /// </summary>
    /// <param name="obj">被验证的对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>验证结果</returns>
    Task<IValidationResult> ValidateAsync(T obj, CancellationToken cancellationToken = default);
}


