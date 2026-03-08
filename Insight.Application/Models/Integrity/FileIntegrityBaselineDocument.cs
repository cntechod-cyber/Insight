namespace Insight.Application.Models.Integrity;

/// <summary>
/// 文件完整性基线文档。
/// </summary>
public sealed class FileIntegrityBaselineDocument
{
    /// <summary>
    /// 基线文件条目集合。
    /// </summary>
    /// <remarks>条目路径使用相对内容根目录的格式。</remarks>
    public IReadOnlyList<FileIntegrityBaselineEntry> Files { get; set; } = Array.Empty<FileIntegrityBaselineEntry>();
}
