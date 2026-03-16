using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 角色权限查询处理器。
/// </summary>
public sealed class GetRolePermissionsQueryHandler : IQueryHandler<GetRolePermissionsQuery, RolePermissionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化角色权限查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetRolePermissionsQueryHandler(AppDbContext dbContext, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理角色权限查询并返回角色权限摘要。
    /// </summary>
    /// <param name="query">角色权限查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public async Task<IResult<RolePermissionSummary>> HandleAsync(GetRolePermissionsQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.RoleName))
        {
            return Result<RolePermissionSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedRoleName = query.RoleName.Trim();
        string[] permissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == normalizedRoleName)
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

        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, permissions, _timeProvider.UtcNow));
    }
}



