namespace Insight.Application.Exceptions;

/// <summary>
/// 验证异常，表示数据验证失败。
/// </summary>
public class ValidationException : ApplicationException
{
    /// <summary>
    /// 验证错误列表。
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// 初始化验证异常。
    /// </summary>
    /// <param name="message">错误消息</param>
    /// <param name="errors">验证错误列表</param>
    public ValidationException(string message, IReadOnlyList<string> errors)
        : base(message, "VALIDATION_ERROR")
    {
        Errors = errors;
    }
}
