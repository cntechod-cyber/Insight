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
    /// 是否必填。
    /// </summary>
    public bool IsRequired { get; init; }

    /// <summary>
    /// 最大长度。
    /// </summary>
    public int? MaxLength { get; init; }

    /// <summary>
    /// 正则校验模式。
    /// </summary>
    public string? RegexPattern { get; init; }

    /// <summary>
    /// 选项集合。
    /// </summary>
    public IReadOnlyCollection<string> OptionItems { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 字段分组名称。
    /// </summary>
    public string? GroupName { get; init; }

    /// <summary>
    /// 显示排序号。
    /// </summary>
    public int SortOrder { get; init; }

    /// <summary>
    /// 字段说明。
    /// </summary>
    public string? Description { get; init; }
}
