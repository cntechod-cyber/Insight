using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 系统保护感知请求接口。
/// </summary>
public interface ISystemProtectionAwareRequest
{
    /// <summary>
    /// 当前请求对应的系统保护操作类型。
    /// </summary>
    SystemProtectionOperationKind ProtectionOperationKind { get; }
}
