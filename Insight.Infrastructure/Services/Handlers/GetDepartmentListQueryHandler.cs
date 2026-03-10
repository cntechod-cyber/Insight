using Insight.Application.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

public sealed class GetDepartmentListQueryHandler : IQueryHandler<GetDepartmentListQuery, IReadOnlyCollection<DepartmentSummary>>
{
    private readonly AppDbContext _dbContext;

    public GetDepartmentListQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IResult<IReadOnlyCollection<DepartmentSummary>>> HandleAsync(
        GetDepartmentListQuery query,
        CancellationToken cancellationToken = default)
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
