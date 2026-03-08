namespace Insight.Application.Models.Integrity;

/// <summary>
/// 文件完整性检查结果。
/// </summary>
public sealed class FileIntegrityCheckResult
{
    /// <summary>
    /// 是否通过完整性校验。
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// 完整性问题列表。
    /// </summary>
    public IReadOnlyList<FileIntegrityIssue> Issues { get; init; } = Array.Empty<FileIntegrityIssue>();

    /// <summary>
    /// 创建成功结果。
    /// </summary>
    /// <returns>通过校验且问题列表为空的结果</returns>
    public static FileIntegrityCheckResult Valid()
    {
        return new FileIntegrityCheckResult
        {
            IsValid = true
        };
    }

    /// <summary>
    /// 创建失败结果。
    /// </summary>
    /// <param name="issues">完整性问题列表</param>
    /// <returns>未通过校验的结果</returns>
    public static FileIntegrityCheckResult Invalid(IReadOnlyList<FileIntegrityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        return new FileIntegrityCheckResult
        {
            IsValid = false,
            Issues = issues
        };
    }
}
