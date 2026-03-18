namespace Insight.Models.Entities;

/// <summary>
/// 用户扩展资料字段别名映射实体。
/// </summary>
public class UserProfileFieldAlias : BaseEntity
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ModuleName { get; set; } = string.Empty;

    /// <summary>
    /// 模块内字段别名编码。
    /// </summary>
    public string AliasCode { get; set; } = string.Empty;

    /// <summary>
    /// 对应的标准字段编码。
    /// </summary>
    public string FieldCode { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}
