namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段别名映射摘要模型。
/// </summary>
public sealed record UserProfileFieldAliasSummary(string ConsumerModuleName, string AliasCode, string FieldCode, bool IsEnabled);
