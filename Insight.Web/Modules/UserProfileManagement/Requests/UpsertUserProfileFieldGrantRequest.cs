namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 新增或更新用户扩展资料字段模块授权请求模型。
/// </summary>
public sealed class UpsertUserProfileFieldGrantRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 字段编码。
    /// </summary>
    public string FieldCode { get; init; } = string.Empty;

    /// <summary>
    /// 是否允许读取。
    /// </summary>
    public bool CanRead { get; init; }

    /// <summary>
    /// 是否允许写入。
    /// </summary>
    public bool CanWrite { get; init; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; } = true;
}
