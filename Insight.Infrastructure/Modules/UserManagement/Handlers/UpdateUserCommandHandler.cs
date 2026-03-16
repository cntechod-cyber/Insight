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
/// 更新用户命令处理器。
/// </summary>
public sealed class UpdateUserCommandHandler : ICommandHandler<UpdateUserCommand, UserSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 用户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    /// <summary>
    /// 请求上下文访问器，用于获取当前用户信息。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化更新用户命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public UpdateUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IRequestContextAccessor? requestContextAccessor = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _requestContextAccessor = requestContextAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 异步处理更新用户命令。
    /// </summary>
    /// <param name="command">更新用户命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户摘要结果。</returns>
    public async Task<IResult<UserSummary>> HandleAsync(UpdateUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (command.DisplayName == null && command.Email == null && command.Roles == null
            && command.PhoneNumber == null && command.AvatarUrl == null && command.DepartmentId == null)
        {
            return Result<UserSummary>.Fail("未提供任何可更新字段。", "USER_UPDATE_EMPTY");
        }

        string normalizedUserId = command.UserId.Trim();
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

                if (command.DepartmentId.HasValue && command.DepartmentId.Value != currentDepartmentId.Value)
                {
                    return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
                }
            }
        }

        if (command.DisplayName != null)
        {
            string displayName = command.DisplayName.Trim();
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return Result<UserSummary>.Fail("显示名称不能为空。", "USER_DISPLAY_NAME_REQUIRED");
            }

            entity.DisplayName = displayName;
        }

        if (command.Email != null)
        {
            string email = command.Email.Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                return Result<UserSummary>.Fail("邮箱地址不能为空。", "USER_EMAIL_REQUIRED");
            }

            bool emailExists = await _dbContext.UserAccounts.AnyAsync(
                item => item.Email == email && item.UserId != normalizedUserId && !item.IsDeleted,
                cancellationToken);
            if (emailExists)
            {
                return Result<UserSummary>.Fail("邮箱地址已存在。", "USER_EMAIL_CONFLICT");
            }

            entity.Email = email;
        }

        if (command.Roles != null)
        {
            IReadOnlyCollection<string> normalizedRoles = command.Roles
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Select(role => role.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (normalizedRoles.Count == 0)
            {
                return Result<UserSummary>.Fail("角色集合不能为空。", "USER_ROLES_REQUIRED");
            }

            HashSet<string> validRoles = await _dbContext.RoleDefinitions
                .AsNoTracking()
                .Where(item => !item.IsDeleted && item.Status == RoleStatus.Active)
                .Select(item => item.RoleName)
                .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);
            if (normalizedRoles.Any(role => !validRoles.Contains(role)))
            {
                return Result<UserSummary>.Fail("角色不存在或已禁用。", "ROLE_NOT_FOUND");
            }

            entity.Roles = SerializeRoles(normalizedRoles);
        }

        if (command.PhoneNumber != null)
        {
            entity.PhoneNumber = string.IsNullOrWhiteSpace(command.PhoneNumber)
                ? null
                : command.PhoneNumber.Trim();
        }

        if (command.AvatarUrl != null)
        {
            entity.AvatarUrl = string.IsNullOrWhiteSpace(command.AvatarUrl)
                ? null
                : command.AvatarUrl.Trim();
        }

        if (command.DepartmentId.HasValue)
        {
            bool departmentExists = await _dbContext.Departments.AnyAsync(
                item => item.Id == command.DepartmentId.Value && item.IsActive && !item.IsDeleted,
                cancellationToken);
            if (!departmentExists)
            {
                return Result<UserSummary>.Fail("部门不存在或已禁用。", "DEPARTMENT_NOT_FOUND");
            }

            entity.DepartmentId = command.DepartmentId;
        }

        entity.UpdatedAt = _timeProvider.UtcNow;
        entity.UpdatedBy = "system";
        await _userRepository.UpdateAsync(entity, cancellationToken);

        IReadOnlyCollection<string> roles = DeserializeRoles(entity.Roles);
        UserSummary summary = new(
            entity.UserId,
            entity.DisplayName,
            entity.Email,
            entity.Status.ToString(),
            roles,
            entity.CreatedAt);
        return Result<UserSummary>.Success(summary);
    }

    private static string SerializeRoles(IReadOnlyCollection<string> roles)
    {
        return string.Join(",", roles);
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



