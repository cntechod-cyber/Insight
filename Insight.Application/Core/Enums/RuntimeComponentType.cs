namespace Insight.Application.Core.Enums;

/// <summary>
/// 运行时组件类型。
/// </summary>
public enum RuntimeComponentType
{
    /// <summary>
    /// 后台工作服务。
    /// </summary>
    BackgroundWorker = 0,

    /// <summary>
    /// 总线处理器。
    /// </summary>
    BusPipeline = 1,

    /// <summary>
    /// 外部依赖。
    /// </summary>
    ExternalDependency = 2,

    /// <summary>
    /// 系统模块。
    /// </summary>
    Module = 3
}
