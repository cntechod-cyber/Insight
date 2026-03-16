using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.RoleManagement.Handlers;

/// <summary>
/// 按角色查询用户列表处理器。
/// </summary>
public sealed class GetRoleUsersQueryHandler :
    IQueryHandler<GetRoleUsersQuery, IPaginatedResult<RoleUserSummary>>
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
    /// 初始化按角色查询用户列表处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public GetRoleUsersQueryHandler(AppDbContext dbContext, IRequestContextAccessor? requestContextAccessor = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _requestContextAccessor = requestContextAccessor;
    }

    /// <summary>
    /// 处理按角色分页查询用户请求。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分页用户摘要结果。</returns>
    public async Task<IResult<IPaginatedResult<RoleUserSummary>>> HandleAsync(GetRoleUsersQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.RoleName))
        {
            return Result<IPaginatedResult<RoleUserSummary>>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = query.RoleName.Trim();
        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize <= 0 ? 20 : Math.Min(query.PageSize, 100);

        IQueryable<UserAccount> source = _dbContext.UserAccounts
            .AsNoTracking()
            .Where(item => !item.IsDeleted && item.Roles.Contains(normalizedRoleName));
        source = await UserDataScopeResolver.ApplyUserScopeAsync(source, _dbContext, _requestContextAccessor, cancellationToken);
        var candidates = await source
            .OrderBy(item => item.UserId)
            .Select(entity => new
            {
                entity.UserId,
                entity.DisplayName,
                entity.Email,
                entity.Status,
                entity.Roles,
                entity.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var matched = candidates
            .Select(entity =>
            {
                string[] roles = DeserializeRoles(entity.Roles);
                return new
                {
                    entity.UserId,
                    entity.DisplayName,
                    entity.Email,
                    Status = entity.Status.ToString(),
                    Roles = roles,
                    entity.CreatedAt,
                    Match = roles.Contains(normalizedRoleName, StringComparer.OrdinalIgnoreCase)
                };
            })
            .Where(item => item.Match)
            .ToList();

        int totalCount = matched.Count;
        List<RoleUserSummary> items = matched
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new RoleUserSummary(
                item.UserId,
                item.DisplayName,
                item.Email,
                item.Status,
                item.Roles,
                item.CreatedAt))
            .ToList();

        IPaginatedResult<RoleUserSummary> pagedResult = new PaginatedResult<RoleUserSummary>(
            items,
            page - 1,
            pageSize,
            totalCount);
        return Result<IPaginatedResult<RoleUserSummary>>.Success(pagedResult);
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



