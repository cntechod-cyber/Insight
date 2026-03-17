using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Commands;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 模块保护测试用控制命令。
/// </summary>
public sealed class TestModuleControlCommand : BaseCommand, IModuleProtectionAwareRequest, ISystemProtectionAwareRequest
{
    /// <summary>
    /// 获取所属模块名称。
    /// </summary>
    public string ModuleName => "Orders";

    /// <summary>
    /// 获取保护操作类型。
    /// </summary>
    public SystemProtectionOperationKind ProtectionOperationKind => SystemProtectionOperationKind.Control;
}
