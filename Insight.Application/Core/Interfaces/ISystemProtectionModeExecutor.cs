namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 系统保护模式执行器接口。
/// </summary>
public interface ISystemProtectionModeExecutor
{
    /// <summary>
    /// 评估当前请求在保护模式下的执行决策。
    /// </summary>
    /// <param name="context">保护模式执行上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保护模式执行决策。</returns>
    Task<SystemProtectionExecutionDecision> EvaluateAsync(SystemProtectionExecutionContext context, CancellationToken cancellationToken = default);
}
