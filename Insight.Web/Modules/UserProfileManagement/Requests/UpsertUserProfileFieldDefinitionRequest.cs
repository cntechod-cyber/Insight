namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 新增或更新用户扩展资料字段定义请求模型。
/// </summary>
public sealed class UpsertUserProfileFieldDefinitionRequest
{
    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 字段显示名称。
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// 字段值类型。
    /// </summary>
    public string ValueType { get; init; } = "Text";

    /// <summary>
    /// 是否为敏感字段。
    /// </summary>
    public bool IsSensitive { get; init; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    /// 字段说明。
    /// </summary>
    public string? Description { get; init; }
}
