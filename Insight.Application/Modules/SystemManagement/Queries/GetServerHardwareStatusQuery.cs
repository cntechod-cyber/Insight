using Insight.Application.Core.Interfaces;

namespace Insight.Application.Modules.SystemManagement.Queries;

/// <summary>
/// 获取服务器硬件状态查询。
/// 用于查询当前部署服务的服务器硬件状态和硬件指纹。
/// </summary>
public sealed class GetServerHardwareStatusQuery : BaseQuery, IModuleProtectionAwareRequest
{
    /// <summary>
    /// 所属模块名称。
    /// </summary>
    public string ModuleName => "SystemManagement";
}
