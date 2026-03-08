namespace Insight.Infrastructure.Options;

/// <summary>
/// 文件完整性基线检查配置项。
/// </summary>
public sealed class FileIntegrityBaselineOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "FileIntegrityBaseline";

    /// <summary>
    /// 是否启用完整性检查。
    /// </summary>
    /// <remarks>默认值为 true。</remarks>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 当检测到完整性异常时是否阻断启动。
    /// </summary>
    /// <remarks>默认值为 false，表示仅告警不阻断。</remarks>
    public bool FailStartupOnIntegrityViolation { get; set; } = false;

    /// <summary>
    /// 最大问题输出数量。
    /// </summary>
    /// <remarks>默认值为 10。</remarks>
    public int MaxReportedIssues { get; set; } = 10;

    /// <summary>
    /// 基线文件路径。
    /// </summary>
    /// <remarks>相对路径将以应用内容根目录为基准解析。</remarks>
    public string BaselineFilePath { get; set; } = "integrity-baseline.json";
}
