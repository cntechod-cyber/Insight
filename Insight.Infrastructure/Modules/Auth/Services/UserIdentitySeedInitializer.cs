using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.Auth.Services;

/// <summary>
/// 初始用户种子初始化器。
/// </summary>
public sealed class UserIdentitySeedInitializer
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
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<UserIdentitySeedInitializer> _logger;

    /// <summary>
    /// 初始化初始用户种子初始化器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志记录器。</param>
    public UserIdentitySeedInitializer(AppDbContext dbContext, IUnitOfWork unitOfWork, ILogger<UserIdentitySeedInitializer> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _userRepository = _unitOfWork.GetRepository<UserAccount, int>();
    }

    /// <summary>
    /// 执行初始用户种子写入。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        DateTime utcNow = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        (string UserId, string DisplayName, string Email, string Roles, string Password)[] seedUsers =
        [
            ("admin", "平台管理员", "admin@insight.local", "admin,identity_admin", "Admin@2026"),
            ("iam.operator", "身份运维", "operator@insight.local", "operator", "Operator@2026"),
            ("iam.auditor", "审计专员", "auditor@insight.local", "auditor", "Auditor@2026")
        ];
        HashSet<string> seedUserIds = seedUsers
            .Select(item => item.UserId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, UserAccount> existingUsers = await _dbContext.UserAccounts
            .Where(item => seedUserIds.Contains(item.UserId))
            .ToDictionaryAsync(item => item.UserId, StringComparer.OrdinalIgnoreCase, cancellationToken);
        int createdCount = 0;
        int updatedCount = 0;

        foreach ((string UserId, string DisplayName, string Email, string Roles, string Password) seedUser in seedUsers)
        {
            if (!existingUsers.TryGetValue(seedUser.UserId, out UserAccount? existing))
            {
                (string passwordSalt, string passwordHash) = CreatePasswordHash(seedUser.Password);
                await _userRepository.AddAsync(new UserAccount
                {
                    UserId = seedUser.UserId,
                    DisplayName = seedUser.DisplayName,
                    Email = seedUser.Email,
                    Roles = seedUser.Roles,
                    Status = UserStatus.Active,
                    PasswordSalt = passwordSalt,
                    PasswordHash = passwordHash,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                createdCount++;
                continue;
            }

            bool changed = false;
            if (!string.Equals(existing.DisplayName, seedUser.DisplayName, StringComparison.Ordinal))
            {
                existing.DisplayName = seedUser.DisplayName;
                changed = true;
            }

            if (!string.Equals(existing.Email, seedUser.Email, StringComparison.OrdinalIgnoreCase))
            {
                existing.Email = seedUser.Email;
                changed = true;
            }

            if (!string.Equals(existing.Roles, seedUser.Roles, StringComparison.OrdinalIgnoreCase))
            {
                existing.Roles = seedUser.Roles;
                changed = true;
            }

            if (existing.Status != UserStatus.Active)
            {
                existing.Status = UserStatus.Active;
                changed = true;
            }

            if (existing.IsDeleted)
            {
                existing.IsDeleted = false;
                existing.DeletedAt = null;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.PasswordSalt) || string.IsNullOrWhiteSpace(existing.PasswordHash))
            {
                (string passwordSalt, string passwordHash) = CreatePasswordHash(seedUser.Password);
                existing.PasswordSalt = passwordSalt;
                existing.PasswordHash = passwordHash;
                changed = true;
            }

            if (changed)
            {
                existing.UpdatedAt = utcNow;
                existing.UpdatedBy = "seed";
                updatedCount++;
            }
        }

        if (createdCount > 0 || updatedCount > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("初始用户种子完成，新增 {CreatedCount} 个，更新 {UpdatedCount} 个。", createdCount, updatedCount);
    }

    private static (string Salt, string Hash) CreatePasswordHash(string password)
    {
        string salt = HashHelper.GenerateSalt(16);
        string hash = HashHelper.HashPassword(password, salt);
        return (salt, hash);
    }
}



