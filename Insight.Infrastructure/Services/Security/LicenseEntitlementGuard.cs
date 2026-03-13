using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 许可证授权能力守卫实现。
/// </summary>
public sealed class LicenseEntitlementGuard : ILicenseEntitlementGuard
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 时间提供者。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// 许可证使用配额仓储。
    /// </summary>
    private readonly IRepository<LicenseUsageQuota, int> _licenseUsageQuotaRepository;

    /// <summary>
    /// 许可证授权能力校验配置。
    /// </summary>
    private readonly LicenseEntitlementOptions _options;

    /// <summary>
    /// 初始化许可证授权能力守卫实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="options">许可证授权能力校验配置。</param>
    /// <param name="timeProvider">时间提供者。</param>
    public LicenseEntitlementGuard(
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        IOptions<LicenseEntitlementOptions>? options = null,
        ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _licenseUsageQuotaRepository = _unitOfWork.GetRepository<LicenseUsageQuota, int>();
        _options = options?.Value ?? new LicenseEntitlementOptions();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 按权限需求检查当前许可证是否允许访问。
    /// </summary>
    /// <param name="requiredPermissions">请求要求的权限集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权能力校验结果。</returns>
    public async Task<LicenseEntitlementCheckResult> CheckAsync(IReadOnlyCollection<string> requiredPermissions, CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<string> protectedPermissions = FilterProtectedPermissions(requiredPermissions);
        if (protectedPermissions.Count == 0)
        {
            return new LicenseEntitlementCheckResult(true, null, null);
        }

        DateTime utcNow = _timeProvider.UtcNow;
        var license = await _dbContext.Licenses
            .AsNoTracking()
            .Where(x => x.Status == LicenseStatus.Active && x.ExpiresAt > utcNow)
            .OrderByDescending(x => x.ActivatedAt ?? x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (license == null)
        {
            return new LicenseEntitlementCheckResult(false, "LICENSE_ENTITLEMENT_NOT_FOUND", "未找到有效许可证，无法访问受保护功能。");
        }

        HashSet<string>? licensedModules = ParseCsvToLowerSet(license.LicensedModules);
        HashSet<string>? licensedFeatures = ParseCsvToLowerSet(license.LicensedFeatures);
        foreach (string requiredPermission in protectedPermissions)
        {
            string normalizedPermission = requiredPermission.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(normalizedPermission))
            {
                continue;
            }

            string module = normalizedPermission.Split('.', StringSplitOptions.RemoveEmptyEntries)[0];
            if (licensedModules != null && licensedModules.Count > 0 && !licensedModules.Contains(module))
            {
                return new LicenseEntitlementCheckResult(
                    false,
                    "LICENSE_MODULE_NOT_LICENSED",
                    $"许可证未授权模块：{module}");
            }

            if (licensedFeatures != null && licensedFeatures.Count > 0 && !licensedFeatures.Contains(normalizedPermission))
            {
                return new LicenseEntitlementCheckResult(
                    false,
                    "LICENSE_FEATURE_NOT_LICENSED",
                    $"许可证未授权功能：{normalizedPermission}");
            }
        }

        if (license.MaxConcurrentSessions is int maxConcurrentSessions)
        {
            int activeSessionCount = await _dbContext.UserSessions
                .AsNoTracking()
                .Where(x => x.RevokedAtUtc == null && x.ExpiresAtUtc > utcNow)
                .CountAsync(cancellationToken);
            if (activeSessionCount > maxConcurrentSessions)
            {
                return new LicenseEntitlementCheckResult(false, "LICENSE_MAX_CONCURRENT_SESSIONS_EXCEEDED", "已超过许可证允许的最大并发会话数。");
            }
        }

        if (license.MaxDailyRequests is int maxDailyRequests)
        {
            LicenseEntitlementCheckResult quotaResult = await CheckAndConsumeDailyQuotaAsync(license.Id, maxDailyRequests, utcNow, cancellationToken);
            if (!quotaResult.IsAllowed)
            {
                return quotaResult;
            }
        }

        return new LicenseEntitlementCheckResult(true, null, null);
    }

    /// <summary>
    /// 过滤出真正需要许可证保护的权限集合。
    /// </summary>
    /// <param name="requiredPermissions">原始请求权限集合。</param>
    /// <returns>需要许可证检查的权限集合。</returns>
    private IReadOnlyCollection<string> FilterProtectedPermissions(IReadOnlyCollection<string> requiredPermissions)
    {
        if (requiredPermissions.Count == 0)
        {
            return Array.Empty<string>();
        }

        HashSet<string> exemptPermissions = new(_options.ExemptPermissions ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        string[] exemptPrefixes = _options.ExemptPermissionPrefixes ?? Array.Empty<string>();
        List<string> protectedPermissions = [];

        foreach (string requiredPermission in requiredPermissions)
        {
            if (string.IsNullOrWhiteSpace(requiredPermission))
            {
                continue;
            }

            string normalizedPermission = requiredPermission.Trim();
            if (exemptPermissions.Contains(normalizedPermission))
            {
                continue;
            }

            bool isPrefixExempt = exemptPrefixes.Any(prefix =>
                !string.IsNullOrWhiteSpace(prefix) &&
                normalizedPermission.StartsWith(prefix.Trim() + ".", StringComparison.OrdinalIgnoreCase));
            if (isPrefixExempt)
            {
                continue;
            }

            protectedPermissions.Add(normalizedPermission);
        }

        return protectedPermissions;
    }

    private async Task<LicenseEntitlementCheckResult> CheckAndConsumeDailyQuotaAsync(
        int licenseId,
        int maxDailyRequests,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        DateTime periodStartUtc = new(utcNow.Year, utcNow.Month, utcNow.Day, 0, 0, 0, DateTimeKind.Utc);
        const int periodSeconds = 86400;
        const string permissionKey = "*";

        LicenseUsageQuota? quota = await _dbContext.LicenseUsageQuotas.FirstOrDefaultAsync(
            x => x.LicenseId == licenseId &&
                 x.PermissionKey == permissionKey &&
                 x.PeriodStartUtc == periodStartUtc &&
                 x.PeriodSeconds == periodSeconds,
            cancellationToken);
        if (quota == null)
        {
            quota = new LicenseUsageQuota
            {
                LicenseId = licenseId,
                PermissionKey = permissionKey,
                PeriodStartUtc = periodStartUtc,
                PeriodSeconds = periodSeconds,
                UsedCount = 1,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _licenseUsageQuotaRepository.AddAsync(quota, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
            return new LicenseEntitlementCheckResult(true, null, null);
        }

        if (quota.UsedCount >= maxDailyRequests)
        {
            return new LicenseEntitlementCheckResult(false, "LICENSE_DAILY_QUOTA_EXCEEDED", "已超过许可证允许的每日请求配额。");
        }

        quota.UsedCount += 1;
        quota.UpdatedAt = utcNow;
        quota.UpdatedBy = "system";
        await _licenseUsageQuotaRepository.UpdateAsync(quota, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return new LicenseEntitlementCheckResult(true, null, null);
    }

    /// <summary>
    /// 将逗号分隔字符串解析为小写集合。
    /// </summary>
    /// <param name="csv">逗号分隔字符串。</param>
    /// <returns>解析后的集合。</returns>
    private static HashSet<string>? ParseCsvToLowerSet(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return null;
        }

        HashSet<string> set = new(StringComparer.OrdinalIgnoreCase);
        foreach (string token in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string normalized = token.Trim().ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(normalized))
            {
                set.Add(normalized);
            }
        }

        return set;
    }
}
