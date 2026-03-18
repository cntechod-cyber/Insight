using Insight.Models.Enums;

namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料字段定义实体。
/// </summary>
public class UserProfileFieldDefinition : BaseEntity
{
    /// <summary>
    /// 字段编码，全局唯一。
    /// </summary>
    public string FieldCode { get; set; } = string.Empty;

    /// <summary>
    /// 字段显示名称。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// 字段值类型。
    /// </summary>
    public UserProfileFieldValueType ValueType { get; set; } = UserProfileFieldValueType.Text;

    /// <summary>
    /// 是否为敏感字段。
    /// </summary>
    public bool IsSensitive { get; set; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// 是否必填。
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// 最大长度。
    /// </summary>
    public int? MaxLength { get; set; }

    /// <summary>
    /// 正则校验模式。
    /// </summary>
    public string? RegexPattern { get; set; }

    /// <summary>
    /// 选项集合序列化字符串。
    /// </summary>
    public string? OptionItemsSerialized { get; set; }

    /// <summary>
    /// 字段分组名称。
    /// </summary>
    public string? GroupName { get; set; }

    /// <summary>
    /// 显示排序号。
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// 字段说明。
    /// </summary>
    public string? Description { get; set; }
}
