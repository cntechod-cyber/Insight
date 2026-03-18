namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料值引用摘要模型。
/// </summary>
public sealed record UserProfileValueReferenceSummary(string ConsumerModuleName, string UserId, string FieldCode, string BusinessType, string BusinessId);
