using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 运行时保护总览查询。
/// </summary>
public sealed class GetRuntimeProtectionOverviewQuery : BaseQuery, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";

    /// <summary>
    /// 组件分页页码，从 1 开始。
    /// </summary>
    public int ComponentPage { get; init; } = 1;

    /// <summary>
    /// 组件分页大小。
    /// </summary>
    public int ComponentPageSize { get; init; } = 10;

    /// <summary>
    /// 事件分页页码，从 1 开始。
    /// </summary>
    public int EventPage { get; init; } = 1;

    /// <summary>
    /// 事件分页大小。
    /// </summary>
    public int EventPageSize { get; init; } = 10;

    /// <summary>
    /// 组件状态筛选。
    /// </summary>
    public RuntimeComponentState? ComponentState { get; init; }

    /// <summary>
    /// 组件类型筛选。
    /// </summary>
    public RuntimeComponentType? ComponentType { get; init; }

    /// <summary>
    /// 组件名称关键字筛选。
    /// </summary>
    public string? ComponentName { get; init; }

    /// <summary>
    /// 事件类型筛选。
    /// </summary>
    public RuntimeProtectionEventKind? EventKind { get; init; }

    /// <summary>
    /// 事件组件名称关键字筛选。
    /// </summary>
    public string? EventComponentName { get; init; }

    /// <summary>
    /// 事件模块名称关键字筛选。
    /// </summary>
    public string? EventModuleName { get; init; }
}
