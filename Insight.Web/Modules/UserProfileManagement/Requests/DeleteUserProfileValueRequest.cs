namespace Insight.Web.Modules.UserProfileManagement.Requests;

/// <summary>
/// 删除用户扩展资料字段值请求模型。
/// </summary>
public sealed class DeleteUserProfileValueRequest
{
    /// <summary>
    /// 业务模块名称。
    /// </summary>
    public string ConsumerModuleName { get; init; } = string.Empty;
}
