namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段目录项模型。
/// </summary>
public sealed record UserProfileFieldCatalogItem(
    string RequestedFieldCode,
    string FieldCode,
    string DisplayName,
    string ValueType,
    bool IsSensitive,
    bool IsRequired,
    int? MaxLength,
    string? RegexPattern,
    bool CanRead,
    bool CanWrite,
    string SourceKind,
    string? Description);
