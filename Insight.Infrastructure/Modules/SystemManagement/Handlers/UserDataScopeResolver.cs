using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

internal static class UserDataScopeResolver
{
    public static async Task<IQueryable<UserAccount>> ApplyUserScopeAsync(
        IQueryable<UserAccount> source,
        AppDbContext dbContext,
        IRequestContextAccessor? requestContextAccessor,
        CancellationToken cancellationToken)
    {
        if (requestContextAccessor == null || !requestContextAccessor.IsAuthenticated)
        {
            return source;
        }

        string? userId = requestContextAccessor.UserId?.Trim();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return source;
        }

        RoleDataScope scope = await ResolveScopeAsync(dbContext, requestContextAccessor, cancellationToken);
        if (scope == RoleDataScope.All)
        {
            return source;
        }

        int? departmentId = await ResolveCurrentUserDepartmentIdAsync(dbContext, requestContextAccessor, cancellationToken);

        if (scope == RoleDataScope.Department && departmentId.HasValue)
        {
            return source.Where(item => item.DepartmentId == departmentId.Value);
        }

        return source.Where(item => item.UserId == userId);
    }

    public static async Task<RoleDataScope> ResolveScopeAsync(
        AppDbContext dbContext,
        IRequestContextAccessor? requestContextAccessor,
        CancellationToken cancellationToken)
    {
        if (requestContextAccessor == null || !requestContextAccessor.IsAuthenticated)
        {
            return RoleDataScope.All;
        }

        IReadOnlyCollection<string> roles = requestContextAccessor.Roles;
        if (roles.Count == 0)
        {
            return RoleDataScope.Self;
        }

        string[] roleNames = roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (roleNames.Length == 0)
        {
            return RoleDataScope.Self;
        }

        List<RoleDataScope> scopes = await dbContext.RoleDefinitions
            .AsNoTracking()
            .Where(item => !item.IsDeleted && roleNames.Contains(item.RoleName))
            .Select(item => item.DataScope)
            .ToListAsync(cancellationToken);

        if (scopes.Contains(RoleDataScope.All))
        {
            return RoleDataScope.All;
        }

        if (scopes.Contains(RoleDataScope.Department))
        {
            return RoleDataScope.Department;
        }

        return RoleDataScope.Self;
    }

    public static async Task<int?> ResolveCurrentUserDepartmentIdAsync(
        AppDbContext dbContext,
        IRequestContextAccessor? requestContextAccessor,
        CancellationToken cancellationToken)
    {
        if (requestContextAccessor == null || !requestContextAccessor.IsAuthenticated)
        {
            return null;
        }

        string? userId = requestContextAccessor.UserId?.Trim();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        int? departmentId = await dbContext.UserAccounts
            .AsNoTracking()
            .Where(item => item.UserId == userId && !item.IsDeleted)
            .Select(item => item.DepartmentId)
            .FirstOrDefaultAsync(cancellationToken);
        return departmentId;
    }
}



