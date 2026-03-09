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

public sealed class GetRoleListQueryHandler : IQueryHandler<GetRoleListQuery, IReadOnlyList<RoleSummary>>
{
    private readonly AppDbContext _dbContext;

    public GetRoleListQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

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
