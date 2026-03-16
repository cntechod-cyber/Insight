using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserManagement.Handlers;

/// <summary>
/// 根据用户标识查询用户信息处理器。
/// </summary>
public sealed class GetUserByUserIdQueryHandler : IQueryHandler<GetUserByUserIdQuery, UserSummary>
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
    /// 初始化根据用户标识查询用户信息处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public GetUserByUserIdQueryHandler(AppDbContext dbContext, IRequestContextAccessor? requestContextAccessor = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _requestContextAccessor = requestContextAccessor;
    }

    /// <summary>
    /// 处理用户查询并返回用户摘要。
    /// </summary>
    /// <param name="query">用户查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public async Task<IResult<UserSummary>> HandleAsync(GetUserByUserIdQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.UserId))
        {
            return Result<UserSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string normalizedUserId = query.UserId.Trim();
        IQueryable<UserAccount> source = _dbContext.UserAccounts
            .AsNoTracking()
            .Where(item => item.UserId == normalizedUserId && !item.IsDeleted);
        source = await UserDataScopeResolver.ApplyUserScopeAsync(source, _dbContext, _requestContextAccessor, cancellationToken);
        UserAccount? entity = await source.FirstOrDefaultAsync(cancellationToken);
        if (entity == null)
        {
            return Result<UserSummary>.Success(null);
        }

        UserSummary summary = new(
            entity.UserId,
            entity.DisplayName,
            entity.Email,
            entity.Status.ToString(),
            DeserializeRoles(entity.Roles),
            entity.CreatedAt);
        return Result<UserSummary>.Success(summary);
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



