namespace Insight.Infrastructure.Modules.UserProfileManagement.Models;

/// <summary>
/// 用户扩展资料字段别名种子模型。
/// </summary>
/// <param name="ModuleName">模块名称。</param>
/// <param name="AliasCode">模块字段别名。</param>
/// <param name="FieldCode">标准字段编码。</param>
public sealed record SeedFieldAlias(string ModuleName, string AliasCode, string FieldCode);
