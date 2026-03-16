using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.RoleManagement.Handlers;

/// <summary>
/// 获取角色列表查询处理器。
/// </summary>
public sealed class GetRoleListQueryHandler : IQueryHandler<GetRoleListQuery, IPaginatedResult<RoleSummary>>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化获取角色列表查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetRoleListQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 异步处理获取角色列表查询。
    /// </summary>
    /// <param name="query">获取角色列表查询。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色摘要列表结果。</returns>
    public async Task<IResult<IPaginatedResult<RoleSummary>>> HandleAsync(GetRoleListQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<RoleDefinition> source = _dbContext.RoleDefinitions.AsNoTracking().Where(item => !item.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            string normalizedName = query.Name.Trim();
            source = source.Where(item => item.RoleName.Contains(normalizedName));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse(query.Status.Trim(), true, out RoleStatus parsedStatus))
            {
                return Result<IPaginatedResult<RoleSummary>>.Fail("角色状态参数无效。", "ROLE_STATUS_INVALID");
            }

            source = source.Where(item => item.Status == parsedStatus);
        }
        else if (query.ActiveOnly)
        {
            source = source.Where(item => item.Status == RoleStatus.Active);
        }

        if (!string.IsNullOrWhiteSpace(query.DataScope))
        {
            if (!Enum.TryParse(query.DataScope.Trim(), true, out RoleDataScope parsedDataScope))
            {
                return Result<IPaginatedResult<RoleSummary>>.Fail("角色数据范围参数无效。", "ROLE_DATA_SCOPE_INVALID");
            }

            source = source.Where(item => item.DataScope == parsedDataScope);
        }

        if (query.CreatedFrom.HasValue)
        {
            source = source.Where(item => item.CreatedAt >= query.CreatedFrom.Value);
        }

        if (query.CreatedTo.HasValue)
        {
            source = source.Where(item => item.CreatedAt <= query.CreatedTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string normalizedKeyword = query.Keyword.Trim();
            source = source.Where(item =>
                item.RoleName.Contains(normalizedKeyword) ||
                (item.Description != null && item.Description.Contains(normalizedKeyword)));
        }

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize <= 0 ? 20 : Math.Min(query.PageSize, 100);
        int totalCount = await source.CountAsync(cancellationToken);
        List<RoleSummary> items = await source
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.RoleName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entity => new RoleSummary(
                entity.RoleName,
                entity.Status.ToString(),
                entity.DataScope.ToString(),
                entity.Description,
                entity.CreatedAt))
            .ToListAsync(cancellationToken);

        IPaginatedResult<RoleSummary> pagedResult = new PaginatedResult<RoleSummary>(
            items,
            page - 1,
            pageSize,
            totalCount);
        return Result<IPaginatedResult<RoleSummary>>.Success(pagedResult);
    }
}



