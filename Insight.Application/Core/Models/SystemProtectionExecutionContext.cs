using Insight.Application.Core.Enums;
using Insight.Application.Modules.SystemManagement.Models;

namespace Insight.Application.Core.Models;

/// <summary>
/// 系统保护执行上下文。
/// </summary>
/// <param name="RequestType">请求类型名称。</param>
/// <param name="RequestId">请求标识。</param>
/// <param name="OperationKind">系统保护操作类型。</param>
/// <param name="Snapshot">当前系统保护状态快照。</param>
public sealed record SystemProtectionExecutionContext(
    string RequestType,
    string RequestId,
    SystemProtectionOperationKind OperationKind,
    SystemProtectionStateSnapshot Snapshot);
