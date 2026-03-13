using Insight.Application.Models.Integrity;

namespace Insight.Application.Models;

/// <summary>
/// 文件完整性状态数据传输对象。
/// </summary>
public sealed class FileIntegrityStatusDto
{
    /// <summary>
    /// 是否启用文件完整性校验。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 最近一次校验是否通过。
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// 最近一次校验时间（UTC）。
    /// </summary>
    public DateTime CheckedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 完整性问题明细。
    /// </summary>
    public IReadOnlyCollection<FileIntegrityIssue> Issues { get; set; } = Array.Empty<FileIntegrityIssue>();
}