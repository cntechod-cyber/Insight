namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 设置用户扩展资料字段值请求模型。
/// </summary>
public sealed class SetUserProfileValueRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;

    /// <summary>
    /// 字段值。
    /// </summary>
    public string Value { get; init; } = string.Empty;
}
