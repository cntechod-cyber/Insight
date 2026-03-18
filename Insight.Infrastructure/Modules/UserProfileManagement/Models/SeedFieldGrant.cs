namespace Insight.Infrastructure.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段授权种子模型。
/// </summary>
/// <param name="ModuleName">模块名称。</param>
/// <param name="FieldCode">标准字段编码。</param>
/// <param name="CanRead">是否可读。</param>
/// <param name="CanWrite">是否可写。</param>
public sealed record SeedFieldGrant(string ModuleName, string FieldCode, bool CanRead, bool CanWrite);
