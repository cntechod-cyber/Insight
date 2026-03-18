using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Handlers;

/// <summary>
/// 获取用户扩展资料字段目录查询处理器。
/// </summary>
public sealed class GetUserProfileFieldCatalogQueryHandler : IQueryHandler<GetUserProfileFieldCatalogQuery, IReadOnlyList<UserProfileFieldCatalogItem>>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化获取用户扩展资料字段目录查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetUserProfileFieldCatalogQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理获取用户扩展资料字段目录查询。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>字段目录结果。</returns>
    public async Task<IResult<IReadOnlyList<UserProfileFieldCatalogItem>>> HandleAsync(GetUserProfileFieldCatalogQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.ConsumerModuleName))
        {
            return Result<IReadOnlyList<UserProfileFieldCatalogItem>>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        string normalizedModuleName = query.ConsumerModuleName.Trim();
        IQueryable<UserProfileFieldGrant> grantSource = _dbContext.UserProfileFieldGrants
            .AsNoTracking()
            .Where(item => item.ModuleName == normalizedModuleName && item.IsEnabled && !item.IsDeleted);
        if (query.WritableOnly)
        {
            grantSource = grantSource.Where(item => item.CanWrite);
        }

        List<UserProfileFieldGrant> grants = await grantSource.ToListAsync(cancellationToken);
        if (grants.Count == 0)
        {
            return Result<IReadOnlyList<UserProfileFieldCatalogItem>>.Success(Array.Empty<UserProfileFieldCatalogItem>());
        }

        string[] fieldCodes = grants.Select(item => item.FieldCode).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Dictionary<string, UserProfileFieldDefinition> definitions = await _dbContext.UserProfileFieldDefinitions
            .AsNoTracking()
            .Where(item => fieldCodes.Contains(item.FieldCode) && item.IsEnabled && !item.IsDeleted)
            .ToDictionaryAsync(item => item.FieldCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
        List<UserProfileFieldAlias> aliases = await _dbContext.UserProfileFieldAliases
            .AsNoTracking()
            .Where(item => item.ModuleName == normalizedModuleName && item.IsEnabled && !item.IsDeleted)
            .ToListAsync(cancellationToken);
        Dictionary<string, string> aliasMap = aliases
            .GroupBy(item => item.FieldCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().AliasCode, StringComparer.OrdinalIgnoreCase);

        List<UserProfileFieldCatalogItem> items = grants
            .Where(grant => definitions.ContainsKey(grant.FieldCode))
            .Select(grant =>
            {
                UserProfileFieldDefinition definition = definitions[grant.FieldCode];
                string requestedFieldCode = aliasMap.TryGetValue(grant.FieldCode, out string? aliasCode)
                    ? aliasCode
                    : definition.FieldCode;
                return new UserProfileFieldCatalogItem(
                    requestedFieldCode,
                    definition.FieldCode,
                    definition.DisplayName,
                    definition.ValueType.ToString(),
                    definition.IsSensitive,
                    definition.IsRequired,
                    definition.MaxLength,
                    definition.RegexPattern,
                    DeserializeOptionItems(definition.OptionItemsSerialized),
                    definition.GroupName,
                    definition.SortOrder,
                    grant.CanRead,
                    grant.CanWrite,
                    string.Equals(requestedFieldCode, definition.FieldCode, StringComparison.OrdinalIgnoreCase) ? "FieldCode" : "Alias",
                    definition.Description);
            })
            .OrderBy(item => item.GroupName)
            .ThenBy(item => item.SortOrder)
            .ThenBy(item => item.RequestedFieldCode)
            .ToList();

        return Result<IReadOnlyList<UserProfileFieldCatalogItem>>.Success(items);
    }

    /// <summary>
    /// 反序列化选项集合。
    /// </summary>
    private static IReadOnlyCollection<string> DeserializeOptionItems(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return Array.Empty<string>();
        }

        return serialized
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
