using Insight.Application.Interfaces;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 获取角色列表查询处理器。
/// </summary>
public sealed class GetRoleListQueryHandler : IQueryHandler<GetRoleListQuery, IReadOnlyList<RoleSummary>>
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
    public async Task<IResult<IReadOnlyList<RoleSummary>>> HandleAsync(GetRoleListQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<RoleDefinition> source = _dbContext.RoleDefinitions.AsNoTracking().Where(item => !item.IsDeleted);
        if (query.ActiveOnly)
        {
            source = source.Where(item => item.Status == RoleStatus.Active);
        }

        List<RoleSummary> roles = await source
            .OrderBy(item => item.RoleName)
            .Select(entity => new RoleSummary(
                entity.RoleName,
                entity.Status.ToString(),
                entity.Description,
                entity.CreatedAt))
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<RoleSummary>>.Success(roles);
    }
}
