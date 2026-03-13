namespace Insight.Infrastructure.Options;

/// <summary>
/// 服务器硬件完整性校验配置项。
/// </summary>
public sealed class HardwareIntegrityOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "HardwareIntegrity";

    /// <summary>
    /// 硬件基线文件路径。
    /// 相对路径时以应用根目录为基准。
    /// </summary>
    public string BaselineFilePath { get; set; } = "hardware-baseline.json";

    /// <summary>
    /// 当基线不存在时是否自动以当前可信硬件状态初始化。
    /// </summary>
    public bool AutoInitializeBaseline { get; set; } = true;
}