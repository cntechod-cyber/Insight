namespace Insight.Application.Core.Validation.Models;

/// <summary>
/// 验证错误，包含错误属性名称和错误消息。
/// </summary>
public class ValidationError
{
    /// <summary>
    /// 初始化验证错误。
    /// </summary>
    /// <param name="propertyName">属性名称</param>
    /// <param name="message">错误消息</param>
    public ValidationError(string propertyName, string message)
    {
        PropertyName = propertyName;
        Message = message;
    }

    /// <summary>
    /// 属性名称。
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// 错误消息。
    /// </summary>
    public string Message { get; }
}


