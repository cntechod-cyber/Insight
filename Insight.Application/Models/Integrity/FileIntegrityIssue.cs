namespace Insight.Application.Models.Integrity;

/// <summary>
/// 文件完整性问题记录。
/// </summary>
/// <param name="FilePath">文件相对路径</param>
/// <param name="Reason">问题原因</param>
public sealed record FileIntegrityIssue(string FilePath, string Reason);
