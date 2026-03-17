using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 组件恢复执行器接口。
/// </summary>
public interface IComponentRecoveryExecutor
{
    /// <summary>
    /// 尝试恢复指定组件。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>组件恢复结果。</returns>
    Task<ComponentRecoveryResult?> TryRecoverAsync(string componentName, CancellationToken cancellationToken = default);
}
