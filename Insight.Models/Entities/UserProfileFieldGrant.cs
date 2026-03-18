namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料字段模块授权实体。
/// </summary>
public class UserProfileFieldGrant : BaseEntity
{
    /// <summary>
    /// 消费该字段的业务模块名称。
    /// </summary>
    public string ModuleName { get; set; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; set; } = string.Empty;

    /// <summary>
    /// 是否允许读取。
    /// </summary>
    public bool CanRead { get; set; }

    /// <summary>
    /// 是否允许写入。
    /// </summary>
    public bool CanWrite { get; set; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}
