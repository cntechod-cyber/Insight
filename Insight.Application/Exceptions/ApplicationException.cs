using Insight.Shared.Exceptions.Models;

namespace Insight.Application.Exceptions;

/// <summary>
/// 应用业务异常，表示在应用逻辑执行中发生的业务错误。
/// </summary>
public class ApplicationException : BusinessException
{
    /// <summary>
    /// 初始化应用异常。
    /// </summary>
    /// <param name="message">错误消息</param>
    /// <param name="errorCode">错误代码</param>
    public ApplicationException(string message, string errorCode = "APPLICATION_ERROR")
        : base(message, errorCode)
    {
    }

    /// <summary>
    /// 初始化应用异常。
    /// </summary>
    /// <param name="message">错误消息</param>
    /// <param name="errorCode">错误代码</param>
    /// <param name="innerException">内部异常</param>
    public ApplicationException(string message, string errorCode, Exception innerException)
        : base(message, errorCode, innerException)
    {
    }
}
