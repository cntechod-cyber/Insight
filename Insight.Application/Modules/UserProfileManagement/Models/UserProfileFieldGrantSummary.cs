namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段模块授权摘要模型。
/// </summary>
public sealed record UserProfileFieldGrantSummary(string ConsumerModuleName, string FieldCode, bool CanRead, bool CanWrite, bool IsEnabled);
