using Insight.Application.Core.Enums;

namespace Insight.Application.Core.Models;

/// <summary>
/// 组件恢复注册信息。
/// </summary>
/// <param name="ComponentName">组件名称。</param>
/// <param name="RecoveryKind">恢复类型。</param>
/// <param name="ModuleName">所属模块名称。</param>
/// <param name="RecoveryAction">恢复动作。</param>
/// <param name="VerificationAction">恢复验证动作。</param>
public sealed record ComponentRecoveryRegistration(string ComponentName, ComponentRecoveryKind RecoveryKind, string ModuleName, Func<CancellationToken, Task<string>> RecoveryAction, Func<CancellationToken, Task<bool>>? VerificationAction);
