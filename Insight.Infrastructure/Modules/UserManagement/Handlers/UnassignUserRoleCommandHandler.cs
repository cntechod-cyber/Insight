using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserManagement.Handlers;

/// <summary>
/// 解除用户角色绑定命令处理器。
/// </summary>
public sealed class UnassignUserRoleCommandHandler : ICommandHandler<UnassignUserRoleCommand, UserSummary>
{
    /// <summary>
    /// 数据库上下文，用于访问用户数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 用户仓储，用于更新用户信息。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    /// <summary>
    /// 用户权限会话版本存储，用于刷新权限版本。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    /// <summary>
    /// 请求上下文访问器，用于获取当前用户与数据范围。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化解除用户角色绑定处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public UnassignUserRoleCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, IRequestContextAccessor? requestContextAccessor = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _requestContextAccessor = requestContextAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理解除用户角色绑定命令。
    /// </summary>
    /// <param name="command">解除用户角色绑定命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户摘要结果。</returns>
    public async Task<IResult<UserSummary>> HandleAsync(UnassignUserRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result<UserSummary>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string normalizedUserId = command.UserId.Trim();
        string normalizedRoleName = command.RoleName.Trim();

        UserAccount? entity = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            item => item.UserId == normalizedUserId && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            return Result<UserSummary>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        RoleDataScope scope = await UserDataScopeResolver.ResolveScopeAsync(_dbContext, _requestContextAccessor, cancellationToken);
        if (scope != RoleDataScope.All && _requestContextAccessor != null && _requestContextAccessor.IsAuthenticated)
        {
            string? currentUserId = _requestContextAccessor.UserId?.Trim();
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
            }

            if (scope == RoleDataScope.Self && !string.Equals(normalizedUserId, currentUserId, StringComparison.OrdinalIgnoreCase))
            {
                return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
            }

            if (scope == RoleDataScope.Department)
            {
                int? currentDepartmentId = await UserDataScopeResolver.ResolveCurrentUserDepartmentIdAsync(
                    _dbContext,
                    _requestContextAccessor,
                    cancellationToken);
                if (!currentDepartmentId.HasValue || entity.DepartmentId != currentDepartmentId.Value)
                {
                    return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
                }
            }
        }

        IReadOnlyCollection<string> roles = DeserializeRoles(entity.Roles);
        if (roles.Count == 0)
        {
            return Result<UserSummary>.Fail("用户未绑定该角色。", "USER_ROLE_NOT_ASSIGNED");
        }

        IReadOnlyCollection<string> remainingRoles = roles
            .Where(role => !string.Equals(role, normalizedRoleName, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (remainingRoles.Count == roles.Count)
        {
            return Result<UserSummary>.Fail("用户未绑定该角色。", "USER_ROLE_NOT_ASSIGNED");
        }

        entity.Roles = SerializeRoles(remainingRoles);
        entity.UpdatedAt = _timeProvider.UtcNow;
        entity.UpdatedBy = "system";
        await _userRepository.UpdateAsync(entity, cancellationToken);
        await _sessionVersionStore.RefreshAsync(normalizedUserId, "RoleUnassigned", cancellationToken);

        UserSummary summary = new(
            entity.UserId,
            entity.DisplayName,
            entity.Email,
            entity.Status.ToString(),
            remainingRoles,
            entity.CreatedAt);
        return Result<UserSummary>.Success(summary);
    }

    private static string SerializeRoles(IReadOnlyCollection<string> roles)
    {
        return roles.Count == 0 ? string.Empty : string.Join(",", roles);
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



