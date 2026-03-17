using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 组件恢复结果。
/// </summary>
/// <param name="ComponentName">组件名称。</param>
/// <param name="RecoveryKind">恢复类型。</param>
/// <param name="ModuleName">所属模块名称。</param>
/// <param name="Succeeded">是否恢复成功。</param>
/// <param name="Verified">是否通过验证。</param>
/// <param name="Detail">结果明细。</param>
public sealed record ComponentRecoveryResult(string ComponentName, ComponentRecoveryKind RecoveryKind, string ModuleName, bool Succeeded, bool Verified, string Detail);
