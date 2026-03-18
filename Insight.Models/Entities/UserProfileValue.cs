namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料值实体。
/// </summary>
public class UserProfileValue : BaseEntity
{
    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; set; } = string.Empty;

    /// <summary>
    /// 字段值。
    /// </summary>
    public string Value { get; set; } = string.Empty;
}
