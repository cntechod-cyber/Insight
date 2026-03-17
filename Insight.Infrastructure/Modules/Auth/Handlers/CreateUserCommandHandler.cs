using Insight.Application.Modules.Auth.Options;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 创建用户命令处理器。
/// </summary>
public sealed class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, UserSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 用户账户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    /// <summary>
    /// 请求上下文访问器，用于获取当前用户信息。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化创建用户命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    public CreateUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IRequestContextAccessor? requestContextAccessor = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _requestContextAccessor = requestContextAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理创建用户命令并返回用户摘要。
    /// </summary>
    /// <param name="command">创建用户命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    public async Task<IResult<UserSummary>> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result<UserSummary>.Fail("显示名称不能为空。", "USER_DISPLAY_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return Result<UserSummary>.Fail("邮箱地址不能为空。", "USER_EMAIL_REQUIRED");
        }

        string normalizedUserId = command.UserId.Trim();
        string normalizedDisplayName = command.DisplayName.Trim();
        string normalizedEmail = command.Email.Trim();
        IReadOnlyCollection<string> normalizedRoles = command.Roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalizedRoles.Count == 0)
        {
            normalizedRoles = new[] { "user" };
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

        bool userExists = await _dbContext.UserAccounts.AnyAsync(
            entity => entity.UserId == normalizedUserId && !entity.IsDeleted,
            cancellationToken);
        if (userExists)
        {
            return Result<UserSummary>.Fail("用户标识已存在。", "USER_ID_CONFLICT");
        }

        bool emailExists = await _dbContext.UserAccounts.AnyAsync(
            entity => entity.Email == normalizedEmail && !entity.IsDeleted,
            cancellationToken);
        if (emailExists)
        {
            return Result<UserSummary>.Fail("邮箱地址已存在。", "USER_EMAIL_CONFLICT");
        }

        UserAccount? deletedUserByUserId = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            entity => entity.UserId == normalizedUserId && entity.IsDeleted,
            cancellationToken);
        UserAccount? deletedUserByEmail = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            entity => entity.Email == normalizedEmail && entity.IsDeleted,
            cancellationToken);
        if (deletedUserByUserId != null && deletedUserByEmail != null && deletedUserByUserId.Id != deletedUserByEmail.Id)
        {
            return Result<UserSummary>.Fail("已删除用户数据存在冲突，无法重新创建。", "USER_RECREATE_CONFLICT");
        }

        int? targetDepartmentId = command.DepartmentId;
        RoleDataScope scope = await UserDataScopeResolver.ResolveScopeAsync(_dbContext, _requestContextAccessor, cancellationToken);
        if (scope != RoleDataScope.All && _requestContextAccessor != null && _requestContextAccessor.IsAuthenticated)
        {
            string? currentUserId = _requestContextAccessor.UserId?.Trim();
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
            }

            if (scope == RoleDataScope.Self)
            {
                return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
            }

            if (scope == RoleDataScope.Department)
            {
                int? currentDepartmentId = await UserDataScopeResolver.ResolveCurrentUserDepartmentIdAsync(
                    _dbContext,
                    _requestContextAccessor,
                    cancellationToken);
                if (!currentDepartmentId.HasValue)
                {
                    return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
                }

                if (targetDepartmentId.HasValue && targetDepartmentId.Value != currentDepartmentId.Value)
                {
                    return Result<UserSummary>.Fail("无权操作当前数据范围之外的用户。", "DATA_SCOPE_FORBIDDEN");
                }

                targetDepartmentId ??= currentDepartmentId.Value;
            }
        }

        if (targetDepartmentId.HasValue)
        {
            bool departmentExists = await _dbContext.Departments.AnyAsync(
                item => item.Id == targetDepartmentId.Value && item.IsActive && !item.IsDeleted,
                cancellationToken);
            if (!departmentExists)
            {
                return Result<UserSummary>.Fail("部门不存在或已禁用。", "DEPARTMENT_NOT_FOUND");
            }
        }

        string? passwordSalt = null;
        string? passwordHash = null;
        if (!string.IsNullOrWhiteSpace(command.Password))
        {
            if (!PasswordPolicy.IsValid(command.Password, new AuthSecurityOptions()))
            {
                return Result<UserSummary>.Fail("密码强度不足。", "PASSWORD_WEAK");
            }

            passwordSalt = HashHelper.GenerateSalt(16);
            passwordHash = HashHelper.HashPassword(command.Password, passwordSalt);
        }

        DateTime utcNow = _timeProvider.UtcNow;
        UserAccount? deletedCandidate = deletedUserByUserId ?? deletedUserByEmail;
        UserAccount entity = deletedCandidate ?? new UserAccount();
        entity.UserId = normalizedUserId;
        entity.DisplayName = normalizedDisplayName;
        entity.Email = normalizedEmail;
        entity.PhoneNumber = command.PhoneNumber?.Trim();
        entity.AvatarUrl = command.AvatarUrl?.Trim();
        entity.DepartmentId = targetDepartmentId;
        entity.Roles = SerializeRoles(normalizedRoles);
        entity.Status = UserStatus.Active;
        entity.PasswordHash = passwordHash;
        entity.PasswordSalt = passwordSalt;
        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.UpdatedAt = utcNow;
        entity.UpdatedBy = "system";
        if (deletedCandidate == null)
        {
            entity.CreatedAt = utcNow;
            entity.CreatedBy = "system";
            await _userRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            await _userRepository.UpdateAsync(entity, cancellationToken);
        }

        UserSummary summary = new(
            entity.UserId,
            entity.DisplayName,
            entity.Email,
            entity.Status.ToString(),
            normalizedRoles,
            entity.CreatedAt);

        return Result<UserSummary>.Success(summary);
    }

    private static string SerializeRoles(IReadOnlyCollection<string> roles)
    {
        return string.Join(",", roles);
    }


}



