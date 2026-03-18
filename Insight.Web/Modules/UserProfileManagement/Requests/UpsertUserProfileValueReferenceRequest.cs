namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 新增或更新用户扩展资料值引用请求模型。
/// </summary>
public sealed class UpsertUserProfileValueReferenceRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 用户标识。
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// 字段编码或别名编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 业务类型。
    /// </summary>
    public string BusinessType { get; init; } = string.Empty;

    /// <summary>
    /// 业务标识。
    /// </summary>
    public string BusinessId { get; init; } = string.Empty;
}
