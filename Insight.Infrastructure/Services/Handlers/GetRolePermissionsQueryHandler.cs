using Insight.Application.Interfaces;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 角色权限查询处理器。
/// </summary>
public sealed class GetRolePermissionsQueryHandler : IQueryHandler<GetRolePermissionsQuery, RolePermissionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化角色权限查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    public GetRolePermissionsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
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
        var permissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == normalizedRoleName)
            .OrderBy(item => item.PermissionName)
            .Select(item => item.PermissionName)
            .ToArrayAsync(cancellationToken);

        return Result<RolePermissionSummary>.Success(
            new RolePermissionSummary(normalizedRoleName, permissions, DateTime.UtcNow));
    }
}
