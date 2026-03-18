using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Handlers;

/// <summary>
/// 获取用户扩展资料查询处理器。
/// </summary>
public sealed class GetUserProfileQueryHandler : IQueryHandler<GetUserProfileQuery, UserProfileDetail>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 请求上下文访问器，用于获取当前用户信息。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;

    /// <summary>
    /// 角色权限校验器。
    /// </summary>
    private readonly IRolePermissionChecker? _rolePermissionChecker;

    /// <summary>
    /// 初始化获取用户扩展资料查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    /// <param name="rolePermissionChecker">角色权限校验器。</param>
    public GetUserProfileQueryHandler(AppDbContext dbContext, IRequestContextAccessor? requestContextAccessor = null, IRolePermissionChecker? rolePermissionChecker = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _requestContextAccessor = requestContextAccessor;
        _rolePermissionChecker = rolePermissionChecker;
    }

    /// <summary>
    /// 处理获取用户扩展资料查询。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户扩展资料详情结果。</returns>
    public async Task<IResult<UserProfileDetail>> HandleAsync(GetUserProfileQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.UserId))
        {
            return Result<UserProfileDetail>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(query.ConsumerModuleName))
        {
            return Result<UserProfileDetail>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        string normalizedUserId = query.UserId.Trim();
        string normalizedModuleName = query.ConsumerModuleName.Trim();
        IQueryable<UserAccount> userSource = _dbContext.UserAccounts
            .AsNoTracking()
            .Where(item => item.UserId == normalizedUserId && !item.IsDeleted);
        userSource = await UserDataScopeResolver.ApplyUserScopeAsync(userSource, _dbContext, _requestContextAccessor, cancellationToken);
        bool userExists = await userSource.AnyAsync(cancellationToken);
        if (!userExists)
        {
            return Result<UserProfileDetail>.Success(null);
        }

        string[] requestedFieldCodes = query.FieldCodes
            .Where(fieldCode => !string.IsNullOrWhiteSpace(fieldCode))
            .Select(fieldCode => fieldCode.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        Dictionary<string, string> aliasMap = requestedFieldCodes.Length == 0
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : await _dbContext.UserProfileFieldAliases
                .AsNoTracking()
                .Where(item => item.ModuleName == normalizedModuleName && requestedFieldCodes.Contains(item.AliasCode) && item.IsEnabled && !item.IsDeleted)
                .ToDictionaryAsync(item => item.AliasCode, item => item.FieldCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
        Dictionary<string, string> reverseAliasMap = aliasMap
            .GroupBy(item => item.Value, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.OrdinalIgnoreCase);
        string[] normalizedRequestedFieldCodes = requestedFieldCodes
            .Select(fieldCode => aliasMap.TryGetValue(fieldCode, out string? mappedFieldCode) ? mappedFieldCode : fieldCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        IQueryable<UserProfileFieldGrant> grantSource = _dbContext.UserProfileFieldGrants
            .AsNoTracking()
            .Where(item => item.ModuleName == normalizedModuleName && item.CanRead && item.IsEnabled && !item.IsDeleted);
        if (normalizedRequestedFieldCodes.Length > 0)
        {
            grantSource = grantSource.Where(item => normalizedRequestedFieldCodes.Contains(item.FieldCode));
        }

        List<UserProfileFieldGrant> grantList = await grantSource.ToListAsync(cancellationToken);
        Dictionary<string, UserProfileFieldGrant> grants = grantList
            .ToDictionary(item => item.FieldCode, StringComparer.OrdinalIgnoreCase);
        if (grants.Count == 0)
        {
            UserProfileDetail emptyDetail = new(normalizedUserId, normalizedModuleName, Array.Empty<UserProfileValueItem>());
            return Result<UserProfileDetail>.Success(emptyDetail);
        }

        bool canReadSensitive = await HasSensitivePermissionAsync(cancellationToken);
        string[] readableFieldCodes = grants.Keys.ToArray();
        List<(UserProfileValue value, UserProfileFieldDefinition definition)> rows = await _dbContext.UserProfileValues
            .AsNoTracking()
            .Where(item => item.UserId == normalizedUserId && readableFieldCodes.Contains(item.FieldCode) && !item.IsDeleted)
            .Join(
                _dbContext.UserProfileFieldDefinitions.AsNoTracking().Where(item => item.IsEnabled && !item.IsDeleted),
                value => value.FieldCode,
                definition => definition.FieldCode,
                (value, definition) => new ValueTuple<UserProfileValue, UserProfileFieldDefinition>(value, definition))
            .ToListAsync(cancellationToken);
        List<UserProfileValueItem> items = rows
            .Select(item =>
            {
                string fieldCode = item.Item2.FieldCode;
                string requestedFieldCode = reverseAliasMap.TryGetValue(fieldCode, out string? aliasCode)
                    ? aliasCode
                    : fieldCode;
                UserProfileFieldGrant grant = grants[fieldCode];
                return new UserProfileValueItem(
                    requestedFieldCode,
                    fieldCode,
                    item.Item2.DisplayName,
                    item.Item2.IsSensitive && !canReadSensitive ? Mask(item.Item1.Value) : item.Item1.Value,
                    item.Item2.IsSensitive,
                    item.Item2.IsSensitive && !canReadSensitive,
                    grant.CanWrite,
                    string.Equals(requestedFieldCode, fieldCode, StringComparison.OrdinalIgnoreCase) ? "FieldCode" : "Alias");
            })
            .OrderBy(item => item.FieldCode)
            .ToList();

        UserProfileDetail detail = new(normalizedUserId, normalizedModuleName, items);
        return Result<UserProfileDetail>.Success(detail);
    }

    /// <summary>
    /// 判断当前用户是否具备敏感资料读取权限。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>具备权限返回 true，否则返回 false。</returns>
    private async Task<bool> HasSensitivePermissionAsync(CancellationToken cancellationToken)
    {
        if (_requestContextAccessor == null || _rolePermissionChecker == null || _requestContextAccessor.Roles.Count == 0)
        {
            return false;
        }

        return await _rolePermissionChecker.HasAnyPermissionAsync(
            _requestContextAccessor.Roles,
            new[] { "userprofiles.read_sensitive" },
            cancellationToken);
    }

    /// <summary>
    /// 对敏感资料值执行简单脱敏。
    /// </summary>
    /// <param name="value">原始值。</param>
    /// <returns>脱敏后的值。</returns>
    private static string Mask(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string normalized = value.Trim();
        if (normalized.Length <= 2)
        {
            return new string('*', normalized.Length);
        }

        if (normalized.Length <= 6)
        {
            return normalized[0] + new string('*', normalized.Length - 2) + normalized[^1];
        }

        return normalized[..2] + new string('*', normalized.Length - 4) + normalized[^2..];
    }
}
