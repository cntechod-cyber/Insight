namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料值历史实体。
/// </summary>
public class UserProfileValueHistory : BaseEntity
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
    /// 历史值。
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// 历史版本号。
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// 变更原因。
    /// </summary>
    public string ChangeReason { get; set; } = string.Empty;
}
