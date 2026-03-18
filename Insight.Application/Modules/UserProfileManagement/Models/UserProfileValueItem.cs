namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段值模型。
/// </summary>
public sealed record UserProfileValueItem(
    string RequestedFieldCode,
    string FieldCode,
    string DisplayName,
    string Value,
    bool IsSensitive,
    bool IsMasked,
    bool CanWrite,
    string SourceKind);
