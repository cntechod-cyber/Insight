using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;

namespace Insight.Application.Validation;

/// <summary>
/// 验证结果实现，用于存储验证过程中产生的错误。
/// </summary>
public class ValidationResult : IValidationResult
{
    /// <summary>
    /// 验证错误列表。
    /// </summary>
    private readonly List<ValidationError> _errors = new();

    /// <summary>
    /// 验证是否成功（没有错误）。
    /// </summary>
    public bool IsValid => _errors.Count == 0;

    /// <summary>
    /// 验证错误的只读列表。
    /// </summary>
    public IReadOnlyList<ValidationError> Errors => _errors.AsReadOnly();

    /// <summary>
    /// 添加验证错误。
    /// </summary>
    /// <param name="error">验证错误</param>
    public void AddError(ValidationError error)
    {
        if (error == null)
        {
            throw new ArgumentNullException(nameof(error));
        }

        _errors.Add(error);
    }

    /// <summary>
    /// 获取所有错误消息。
    /// </summary>
    /// <returns>错误消息列表</returns>
    public IReadOnlyList<string> GetErrorMessages()
    {
        return _errors.Select(e => e.Message).ToList();
    }
}
