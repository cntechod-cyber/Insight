namespace Insight.Application.Exceptions;

/// <summary>
/// 业务规则违反异常，表示违反了业务规则。
/// </summary>
public class BusinessRuleException : ApplicationException
{
    /// <summary>
    /// 初始化业务规则违反异常。
    /// </summary>
    /// <param name="message">错误消息</param>
    public BusinessRuleException(string message)
        : base(message, "BUSINESS_RULE_VIOLATION")
    {
    }
}
