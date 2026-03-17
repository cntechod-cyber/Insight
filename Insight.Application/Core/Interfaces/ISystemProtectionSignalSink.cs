using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 系统保护信号接收接口。
/// </summary>
public interface ISystemProtectionSignalSink
{
    /// <summary>
    /// 上报系统保护信号。
    /// </summary>
    /// <param name="signal">系统保护信号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>协调决策结果。</returns>
    Task<SystemProtectionCoordinationDecision> ReportAsync(SystemProtectionSignal signal, CancellationToken cancellationToken = default);
}
