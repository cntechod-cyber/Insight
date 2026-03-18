namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 新增或更新用户扩展资料字段别名映射请求模型。
/// </summary>
public sealed class UpsertUserProfileFieldAliasRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 字段别名编码。
    /// </summary>
    public string AliasCode { get; init; } = string.Empty;

    /// <summary>
    /// 标准字段编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; } = true;
}
