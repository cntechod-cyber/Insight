namespace Insight.Application.Models;

/// <summary>
/// 服务器硬件基线数据传输对象。
/// </summary>
public sealed class ServerHardwareBaselineDto
{
    /// <summary>
    /// 是否已存在硬件基线。
    /// </summary>
    public bool Exists { get; set; }

    /// <summary>
    /// 硬件基线快照。
    /// </summary>
    public ServerHardwareSnapshot? Baseline { get; set; }
}