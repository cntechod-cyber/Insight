using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Options;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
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
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 批量导入用户命令处理器。
/// </summary>
public sealed class ImportUsersCommandHandler : ICommandHandler<ImportUsersCommand, IReadOnlyCollection<UserSummary>>
{
    /// <summary>
    /// 数据库上下文，用于读取用户数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 认证安全配置。
    /// </summary>
    private readonly AuthSecurityOptions _options;
    /// <summary>
    /// 用户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化批量导入用户命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="options">认证安全配置。</param>
    public ImportUsersCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _userRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserAccount, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理批量导入用户命令。
    /// </summary>
    /// <param name="command">批量导入用户命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导入结果。</returns>
    public async Task<IResult<IReadOnlyCollection<UserSummary>>> HandleAsync(ImportUsersCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Users.Count == 0)
        {
            return Result<IReadOnlyCollection<UserSummary>>.Fail("导入用户为空。", "USER_IMPORT_EMPTY");
        }

        List<ImportUserItem> items = command.Users
            .Where(item => !string.IsNullOrWhiteSpace(item.UserId))
            .ToList();
        if (items.Count == 0)
        {
            return Result<IReadOnlyCollection<UserSummary>>.Fail("导入用户为空。", "USER_IMPORT_EMPTY");
        }

        HashSet<string> requestUserIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> requestEmails = new(StringComparer.OrdinalIgnoreCase);
        foreach (ImportUserItem item in items)
        {
            if (!requestUserIds.Add(item.UserId.Trim()))
            {
                return Result<IReadOnlyCollection<UserSummary>>.Fail("存在重复用户标识。", "USER_IMPORT_DUPLICATE_ID");
            }

            if (!string.IsNullOrWhiteSpace(item.Email))
            {
                string email = item.Email.Trim();
                if (!requestEmails.Add(email))
                {
                    return Result<IReadOnlyCollection<UserSummary>>.Fail("存在重复邮箱。", "USER_IMPORT_DUPLICATE_EMAIL");
                }
            }
        }

        string[] userIds = requestUserIds.ToArray();
        bool userIdExists = await _dbContext.UserAccounts.AnyAsync(
            item => userIds.Contains(item.UserId) && !item.IsDeleted,
            cancellationToken);
        if (userIdExists)
        {
            return Result<IReadOnlyCollection<UserSummary>>.Fail("存在已占用的用户标识。", "USER_IMPORT_USERID_CONFLICT");
        }

        string[] emails = requestEmails.ToArray();
        if (emails.Length > 0)
        {
            bool emailExists = await _dbContext.UserAccounts.AnyAsync(
                item => emails.Contains(item.Email) && !item.IsDeleted,
                cancellationToken);
            if (emailExists)
            {
                return Result<IReadOnlyCollection<UserSummary>>.Fail("存在已占用的邮箱。", "USER_IMPORT_EMAIL_CONFLICT");
            }
        }

        int[] departmentIds = items.Where(item => item.DepartmentId.HasValue)
            .Select(item => item.DepartmentId!.Value)
            .Distinct()
            .ToArray();
        if (departmentIds.Length > 0)
        {
            int count = await _dbContext.Departments.CountAsync(
                item => departmentIds.Contains(item.Id) && item.IsActive && !item.IsDeleted,
                cancellationToken);
            if (count != departmentIds.Length)
            {
                return Result<IReadOnlyCollection<UserSummary>>.Fail("存在无效部门。", "DEPARTMENT_NOT_FOUND");
            }
        }

        DateTime now = _timeProvider.UtcNow;
        List<UserAccount> entities = new();
        foreach (ImportUserItem item in items)
        {
            IReadOnlyCollection<string> roles = item.Roles.Count > 0
                ? item.Roles.Where(role => !string.IsNullOrWhiteSpace(role)).Select(role => role.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                : new[] { "user" };

            string? passwordSalt = null;
            string? passwordHash = null;
            if (!string.IsNullOrWhiteSpace(item.Password))
            {
                if (!PasswordPolicy.IsValid(item.Password, _options))
                {
                    return Result<IReadOnlyCollection<UserSummary>>.Fail("存在弱密码。", "PASSWORD_WEAK");
                }

                passwordSalt = HashHelper.GenerateSalt(16);
                passwordHash = HashHelper.HashPassword(item.Password, passwordSalt);
            }

            entities.Add(new UserAccount
            {
                UserId = item.UserId.Trim(),
                DisplayName = item.DisplayName.Trim(),
                Email = item.Email.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(item.PhoneNumber) ? null : item.PhoneNumber.Trim(),
                AvatarUrl = string.IsNullOrWhiteSpace(item.AvatarUrl) ? null : item.AvatarUrl.Trim(),
                DepartmentId = item.DepartmentId,
                Roles = string.Join(",", roles),
                Status = UserStatus.Active,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                CreatedAt = now,
                CreatedBy = "system"
            });
        }

        foreach (UserAccount entity in entities)
        {
            await _userRepository.AddAsync(entity, cancellationToken);
        }

        IReadOnlyCollection<UserSummary> result = entities
            .OrderBy(entity => entity.UserId)
            .Select(entity => new UserSummary(
                entity.UserId,
                entity.DisplayName,
                entity.Email,
                entity.Status.ToString(),
                DeserializeRoles(entity.Roles),
                entity.CreatedAt))
            .ToArray();
        return Result<IReadOnlyCollection<UserSummary>>.Success(result);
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



