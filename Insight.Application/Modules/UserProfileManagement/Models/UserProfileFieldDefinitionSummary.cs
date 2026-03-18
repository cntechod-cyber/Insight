namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段定义摘要模型。
/// </summary>
public sealed record UserProfileFieldDefinitionSummary(
    string FieldCode,
    string DisplayName,
    string ValueType,
    bool IsSensitive,
    bool IsEnabled,
    bool IsRequired,
    int? MaxLength,
    string? RegexPattern,
    IReadOnlyCollection<string> OptionItems,
    string? GroupName,
    int SortOrder,
    string? Description);
