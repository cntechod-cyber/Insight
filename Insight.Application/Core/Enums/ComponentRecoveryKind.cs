namespace Insight.Application.Core.Enums;

/// <summary>
/// 组件恢复类型。
/// </summary>
public enum ComponentRecoveryKind
{
    /// <summary>
    /// 重建连接。
    /// </summary>
    RebuildConnection = 0,

    /// <summary>
    /// 重启后台工作循环。
    /// </summary>
    RestartWorker = 1,

    /// <summary>
    /// 恢复消费者。
    /// </summary>
    RecoverConsumer = 2
}
