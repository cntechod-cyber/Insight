using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;

namespace Insight.Infrastructure.Core.Resilience.Services;

/// <summary>
/// 空操作系统保护模式执行器。
/// </summary>
public sealed class NoOpSystemProtectionModeExecutor : ISystemProtectionModeExecutor
{
    /// <summary>
    /// 评估当前请求在保护模式下的执行决策。
    /// </summary>
    /// <param name="context">保护模式执行上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>始终允许通过的执行决策。</returns>
    public Task<SystemProtectionExecutionDecision> EvaluateAsync(SystemProtectionExecutionContext context, CancellationToken cancellationToken = default)
    {
        _ = context ?? throw new ArgumentNullException(nameof(context));
        return Task.FromResult(SystemProtectionExecutionDecision.Allow());
    }
}
