using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 用户最终权限查询处理器。
/// </summary>
public sealed class GetUserEffectivePermissionsQueryHandler :
    IQueryHandler<GetUserEffectivePermissionsQuery, UserEffectivePermissionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化用户最终权限查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetUserEffectivePermissionsQueryHandler(AppDbContext dbContext, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理按用户聚合权限查询并返回最终权限摘要。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户最终权限摘要结果。</returns>
    public async Task<IResult<UserEffectivePermissionSummary>> HandleAsync(GetUserEffectivePermissionsQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.UserId))
        {
            return Result<UserEffectivePermissionSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string normalizedUserId = query.UserId.Trim();
        UserAccount? user = await _dbContext.UserAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == normalizedUserId && !item.IsDeleted, cancellationToken);
        if (user == null)
        {
            return Result<UserEffectivePermissionSummary>.Success(null);
        }

        string[] roles = DeserializeRoles(user.Roles);
        if (roles.Length == 0)
        {
            return Result<UserEffectivePermissionSummary>.Success(
                new UserEffectivePermissionSummary(
                    normalizedUserId,
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    _timeProvider.UtcNow));
        }

        string[] permissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => !item.IsDeleted && roles.Contains(item.RoleName))
            .GroupJoin(
                _dbContext.PermissionResources.AsNoTracking(),
                binding => binding.ResourceId,
                resource => (int?)resource.Id,
                (binding, resources) => new
                {
                    binding.PermissionName,
                    ResourcePermissionName = resources
                        .Select(item => item.PermissionName)
                        .FirstOrDefault()
                })
            .Select(item => string.IsNullOrWhiteSpace(item.ResourcePermissionName)
                ? item.PermissionName
                : item.ResourcePermissionName!)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct()
            .OrderBy(item => item)
            .ToArrayAsync(cancellationToken);

        return Result<UserEffectivePermissionSummary>.Success(
            new UserEffectivePermissionSummary(
                normalizedUserId,
                roles,
                permissions,
                _timeProvider.UtcNow));
    }

    /// <summary>
    /// 将角色字符串反序列化为角色数组。
    /// </summary>
    /// <param name="serializedRoles">角色序列化字符串。</param>
    /// <returns>角色数组。</returns>
    private static string[] DeserializeRoles(string serializedRoles)
    {
        if (string.IsNullOrWhiteSpace(serializedRoles))
        {
            return Array.Empty<string>();
        }

        return serializedRoles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}



