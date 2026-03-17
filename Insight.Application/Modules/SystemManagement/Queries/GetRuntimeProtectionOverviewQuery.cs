using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 运行时保护总览查询。
/// </summary>
public sealed class GetRuntimeProtectionOverviewQuery : BaseQuery, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 获取所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";

    /// <summary>
    /// 获取最近事件数量上限。
    /// </summary>
    public int EventLimit { get; init; } = 20;
}
