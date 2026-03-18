namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料值引用实体。
/// </summary>
public class UserProfileValueReference : BaseEntity
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ModuleName { get; set; } = string.Empty;

    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; set; } = string.Empty;

    /// <summary>
    /// 业务类型。
    /// </summary>
    public string BusinessType { get; set; } = string.Empty;

    /// <summary>
    /// 业务标识。
    /// </summary>
    public string BusinessId { get; set; } = string.Empty;
}
