using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.DepartmentManagement.Handlers;

/// <summary>
/// 部门列表查询处理器。
/// </summary>
public sealed class GetDepartmentListQueryHandler : IQueryHandler<GetDepartmentListQuery, IReadOnlyCollection<DepartmentSummary>>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化部门列表查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetDepartmentListQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 处理部门列表查询并返回部门摘要列表。
    /// </summary>
    /// <param name="query">部门列表查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public async Task<IResult<IReadOnlyCollection<DepartmentSummary>>> HandleAsync(GetDepartmentListQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<Department> source = _dbContext.Departments.AsNoTracking()
            .Where(item => !item.IsDeleted);

        if (!query.IncludeInactive)
        {
            source = source.Where(item => item.IsActive);
        }

        List<DepartmentSummary> items = await source
            .OrderBy(item => item.ParentId)
            .ThenBy(item => item.Name)
            .Select(item => new DepartmentSummary(
                item.Id,
                item.DepartmentCode,
                item.Name,
                item.ParentId,
                item.IsActive,
                item.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyCollection<DepartmentSummary>>.Success(items);
    }
}



