namespace Insight.Application.Models.Integrity;

/// <summary>
/// 文件完整性基线条目。
/// </summary>
public sealed class FileIntegrityBaselineEntry
{
    /// <summary>
    /// 文件相对路径。
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// 文件内容 SHA256 哈希。
    /// </summary>
    public string Sha256 { get; set; } = string.Empty;
}
