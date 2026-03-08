using Insight.Application.Models.Integrity;

namespace Insight.Application.Interfaces;

/// <summary>
/// 文件完整性检查器接口。
/// </summary>
public interface IFileIntegrityChecker
{
    /// <summary>
    /// 执行一次完整性检查。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>包含通过状态与问题明细的完整性检查结果</returns>
    Task<FileIntegrityCheckResult> CheckAsync(CancellationToken cancellationToken = default);
}
