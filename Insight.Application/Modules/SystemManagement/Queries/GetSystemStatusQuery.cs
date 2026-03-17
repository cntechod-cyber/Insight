using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 系统状态查询请求模型。
/// </summary>
public sealed class GetSystemStatusQuery : BaseQuery, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
