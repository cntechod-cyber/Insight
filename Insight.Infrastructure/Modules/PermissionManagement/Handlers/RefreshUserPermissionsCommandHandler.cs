using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 刷新用户权限命令处理器。
/// </summary>
public sealed class RefreshUserPermissionsCommandHandler :
    ICommandHandler<RefreshUserPermissionsCommand, UserEffectivePermissionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 用户权限会话版本存储，用于刷新权限缓存。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化刷新用户权限命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    public RefreshUserPermissionsCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 刷新并返回用户当前有效权限。
    /// </summary>
    /// <param name="command">刷新用户权限命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户最终权限摘要结果。</returns>
    public async Task<IResult<UserEffectivePermissionSummary>> HandleAsync(RefreshUserPermissionsCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserEffectivePermissionSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string normalizedUserId = command.UserId.Trim();
        UserAccount? user = await _dbContext.UserAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == normalizedUserId && !item.IsDeleted, cancellationToken);
        if (user == null)
        {
            return Result<UserEffectivePermissionSummary>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        string[] roles = DeserializeRoles(user.Roles);
        string[] permissions = roles.Length == 0
            ? Array.Empty<string>()
            : await _dbContext.RolePermissionBindings
                .AsNoTracking()
                .Where(item => !item.IsDeleted && roles.Contains(item.RoleName))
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
        string sessionVersion = await _sessionVersionStore.RefreshAsync(normalizedUserId, "ManualRefresh", cancellationToken);
        return Result<UserEffectivePermissionSummary>.Success(
            new UserEffectivePermissionSummary(
                normalizedUserId,
                roles,
                permissions,
                _timeProvider.UtcNow,
                sessionVersion));
    }

    /// <summary>
    /// 将角色字符串反序列化为角色数组。
    /// </summary>
    /// <param name="serializedRoles">角色序列化字符串。</param>
    /// <returns>角色数组。</returns>
    private static string[] DeserializeRoles(string serializedRoles)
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



