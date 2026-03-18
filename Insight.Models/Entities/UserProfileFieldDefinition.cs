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
    /// 字段说明。
    /// </summary>
    public string? Description { get; set; }
}
