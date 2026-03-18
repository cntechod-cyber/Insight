namespace Insight.Application.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料详情模型。
/// </summary>
public sealed record UserProfileDetail(string UserId, string ConsumerModuleName, IReadOnlyCollection<UserProfileValueItem> Items);
