using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserManagement.Handlers;

/// <summary>
/// 用户列表查询处理器。
/// </summary>
public sealed class GetUserListQueryHandler : IQueryHandler<GetUserListQuery, IReadOnlyList<UserSummary>>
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
    /// 初始化用户列表查询处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public GetUserListQueryHandler(AppDbContext dbContext, IRequestContextAccessor? requestContextAccessor = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _requestContextAccessor = requestContextAccessor;
    }

    /// <summary>
    /// 处理用户列表查询并返回用户摘要列表。
    /// </summary>
    /// <param name="query">用户列表查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public async Task<IResult<IReadOnlyList<UserSummary>>> HandleAsync(GetUserListQuery query, CancellationToken cancellationToken = default)
    {
        IQueryable<UserAccount> source = _dbContext.UserAccounts.AsNoTracking().Where(item => !item.IsDeleted);
        source = await UserDataScopeResolver.ApplyUserScopeAsync(source, _dbContext, _requestContextAccessor, cancellationToken);
        if (query.ActiveOnly)
        {
            source = source.Where(item => item.Status == UserStatus.Active);
        }

        if (query.DepartmentId.HasValue)
        {
            source = source.Where(item => item.DepartmentId == query.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            string keyword = query.Keyword.Trim();
            source = source.Where(item => item.UserId.Contains(keyword) || item.DisplayName.Contains(keyword) || item.Email.Contains(keyword));
        }

        List<UserSummary> users = await source
            .OrderBy(item => item.UserId)
            .Select(entity => new UserSummary(
                entity.UserId,
                entity.DisplayName,
                entity.Email,
                entity.Status.ToString(),
                DeserializeRoles(entity.Roles),
                entity.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<UserSummary>>.Success(users);
    }

    private static IReadOnlyCollection<string> DeserializeRoles(string serializedRoles)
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



