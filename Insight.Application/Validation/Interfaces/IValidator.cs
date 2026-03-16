namespace Insight.Application.Core.Validation.Interfaces;

/// <summary>
/// 验证器接口，定义对象验证的标准方法。
/// </summary>
/// <typeparam name="T">被验证对象的类型</typeparam>
public interface IValidator<in T>
{
    /// <summary>
    /// 异步验证对象。
    /// </summary>
    /// <param name="obj">被验证的对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>验证结果</returns>
    Task<IValidationResult> ValidateAsync(T obj, CancellationToken cancellationToken = default);
}


