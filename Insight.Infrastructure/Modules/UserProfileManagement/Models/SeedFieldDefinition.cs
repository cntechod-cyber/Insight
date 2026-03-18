using Insight.Models.Enums;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段定义种子模型。
/// </summary>
/// <param name="FieldCode">字段编码。</param>
/// <param name="DisplayName">显示名称。</param>
/// <param name="ValueType">字段值类型。</param>
/// <param name="IsSensitive">是否为敏感字段。</param>
/// <param name="IsRequired">是否必填。</param>
/// <param name="MaxLength">最大长度。</param>
/// <param name="RegexPattern">正则校验表达式。</param>
/// <param name="OptionItems">候选项集合。</param>
/// <param name="GroupName">字段分组名称。</param>
/// <param name="SortOrder">排序号。</param>
/// <param name="Description">字段说明。</param>
public sealed record SeedFieldDefinition(
    string FieldCode,
    string DisplayName,
    UserProfileFieldValueType ValueType,
    bool IsSensitive,
    bool IsRequired,
    int? MaxLength,
    string? RegexPattern,
    IReadOnlyCollection<string> OptionItems,
    string? GroupName,
    int SortOrder,
    string? Description);
