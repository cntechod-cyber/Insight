namespace Insight.Application.Core.Models;

/// <summary>
/// 系统保护执行决策。
/// </summary>
/// <param name="ShouldBlock">是否应阻断请求。</param>
/// <param name="Reason">阻断原因。</param>
/// <param name="ErrorCode">阻断错误码。</param>
public sealed record SystemProtectionExecutionDecision(bool ShouldBlock, string? Reason, string? ErrorCode)
{
    /// <summary>
    /// 创建允许通过的执行决策。
    /// </summary>
    /// <returns>允许通过的执行决策。</returns>
    public static SystemProtectionExecutionDecision Allow()
    {
        return new SystemProtectionExecutionDecision(false, null, null);
    }

    /// <summary>
    /// 创建阻断请求的执行决策。
    /// </summary>
    /// <param name="reason">阻断原因。</param>
    /// <param name="errorCode">阻断错误码。</param>
    /// <returns>阻断请求的执行决策。</returns>
    public static SystemProtectionExecutionDecision Block(string reason, string errorCode)
    {
        return new SystemProtectionExecutionDecision(true, reason, errorCode);
    }
}
