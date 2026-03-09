using Insight.Application.Interfaces;
using Insight.Application.Models.Integrity;
using Insight.Infrastructure.Data;
using Insight.Shared.Cache.Interfaces;
using Insight.Web.Services.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Insight.Web.Services.HealthChecks;

/// <summary>
/// 启动就绪健康检查，验证关键依赖是否满足服务就绪条件。
/// </summary>
public sealed class StartupReadinessHealthCheck : IHealthCheck
{
    private const string CriticalSeverity = "critical";
    /// <summary>
    /// 配置提供器，用于读取连接字符串等配置。
    /// </summary>
    private readonly IConfiguration _configuration;
    /// <summary>
    /// 认证配置选项，用于校验 API Key 是否配置。
    /// </summary>
    private readonly HeaderAuthenticationOptions _authenticationOptions;
    /// <summary>
    /// API 版本治理配置选项，用于校验版本策略配置有效性。
    /// </summary>
    private readonly ApiVersioningOptions _apiVersioningOptions;
    /// <summary>
    /// 数据库上下文，用于验证数据库可用性。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 文件完整性检查器，用于校验关键文件未被篡改。
    /// </summary>
    private readonly IFileIntegrityChecker? _fileIntegrityChecker;

    /// <summary>
    /// 服务提供器，用于检查关键依赖是否注册。
    /// </summary>
    private readonly IServiceProvider? _serviceProvider;

    /// <summary>
    /// 启动就绪所需的关键服务类型集合。
    /// </summary>
    private static readonly Type[] RequiredServiceTypes =
    {
        typeof(ICacheService),
        typeof(IDistributedLock),
        typeof(IFeatureFlagService)
    };

    /// <summary>
    /// 初始化启动就绪健康检查实例。
    /// </summary>
    /// <param name="configuration">配置提供器</param>
    /// <param name="authenticationOptions">认证配置选项</param>
    /// <param name="dbContext">数据库上下文</param>
    /// <param name="fileIntegrityChecker">文件完整性检查器</param>
    /// <param name="serviceProvider">服务提供器</param>
    public StartupReadinessHealthCheck(IConfiguration configuration, IOptions<HeaderAuthenticationOptions> authenticationOptions, AppDbContext dbContext, IFileIntegrityChecker? fileIntegrityChecker = null, IServiceProvider? serviceProvider = null, ApiVersioningOptions? apiVersioningOptions = null)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _authenticationOptions = authenticationOptions?.Value ?? throw new ArgumentNullException(nameof(authenticationOptions));
        _apiVersioningOptions = apiVersioningOptions ?? new ApiVersioningOptions();
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _fileIntegrityChecker = fileIntegrityChecker;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// 执行健康检查并返回就绪状态结果。
    /// </summary>
    /// <param name="context">健康检查上下文</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>健康检查结果</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        List<ReadinessFailure> failures = new();

        string? connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            failures.Add(new ReadinessFailure(CriticalSeverity, "config", "connection string is missing"));
        }

        if (string.IsNullOrWhiteSpace(_authenticationOptions.ApiKey))
        {
            failures.Add(new ReadinessFailure(CriticalSeverity, "secret", "authentication api key is missing"));
        }

        foreach (string failure in ValidateApiVersioningConfiguration(_apiVersioningOptions))
        {
            failures.Add(new ReadinessFailure(CriticalSeverity, "config", failure));
        }

        if (!await CanConnectDatabaseAsync(cancellationToken))
        {
            failures.Add(new ReadinessFailure(CriticalSeverity, "database", "database is not reachable"));
        }

        if (_serviceProvider != null)
        {
            foreach (string dependencyFailure in CheckRequiredDependencies(_serviceProvider))
            {
                failures.Add(new ReadinessFailure(CriticalSeverity, "dependency", dependencyFailure));
            }
        }

        if (_fileIntegrityChecker != null)
        {
            FileIntegrityCheckResult integrityResult = await _fileIntegrityChecker.CheckAsync(cancellationToken);
            if (!integrityResult.IsValid)
            {
                failures.Add(new ReadinessFailure(CriticalSeverity, "integrity", "file integrity baseline check failed"));
                foreach (FileIntegrityIssue issue in integrityResult.Issues.Take(3))
                {
                    failures.Add(new ReadinessFailure(CriticalSeverity, "integrity", $"integrity issue: {issue.FilePath} ({issue.Reason})"));
                }
            }
        }

        if (failures.Count == 0)
        {
            Dictionary<string, object> healthyDetails = BuildSeedDetails();
            if (healthyDetails.Count == 0)
            {
                return HealthCheckResult.Healthy("ready");
            }

            return HealthCheckResult.Healthy("ready", healthyDetails);
        }

        string[] failureMessages = failures
            .Select(FormatFailure)
            .ToArray();
        Dictionary<string, object> details = new()
        {
            ["failure_count"] = failureMessages.Length,
            ["critical_count"] = failures.Count(x => string.Equals(x.Severity, CriticalSeverity, StringComparison.OrdinalIgnoreCase)),
            ["categories"] = failures.Select(x => x.Category).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray(),
            ["failures"] = failureMessages
        };
        foreach ((string key, object value) in BuildSeedDetails())
        {
            details[key] = value;
        }
        return HealthCheckResult.Unhealthy($"readiness check failed; {string.Join("; ", failureMessages)}", data: details);
    }

    private Dictionary<string, object> BuildSeedDetails()
    {
        Dictionary<string, object> details = new();
        IRolePermissionSeedStatusStore? seedStatusStore = _serviceProvider?.GetService<IRolePermissionSeedStatusStore>();
        if (seedStatusStore == null)
        {
            return details;
        }

        RolePermissionSeedStatusSnapshot snapshot = seedStatusStore.GetSnapshot();
        details["role_permission_seed_state"] = snapshot.State;
        details["role_permission_seed_added_count"] = snapshot.AddedCount;
        details["role_permission_seed_reason"] = snapshot.Reason;
        details["role_permission_seed_duration_ms"] = snapshot.DurationMs;
        details["role_permission_seed_updated_at_utc"] = snapshot.UpdatedAtUtc;
        return details;
    }

    private static string FormatFailure(ReadinessFailure failure)
    {
        return $"{failure.Severity}:{failure.Category}:{failure.Message}";
    }

    private static IReadOnlyList<string> CheckRequiredDependencies(IServiceProvider serviceProvider)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        IServiceProvider scopedProvider = scope.ServiceProvider;
        List<string> failures = new();
        foreach (Type serviceType in RequiredServiceTypes)
        {
            if (scopedProvider.GetService(serviceType) == null)
            {
                failures.Add($"service {serviceType.Name} is not registered");
            }
        }

        return failures;
    }

    private static IReadOnlyList<string> ValidateApiVersioningConfiguration(ApiVersioningOptions options)
    {
        List<string> failures = new();
        if (string.IsNullOrWhiteSpace(options.HeaderName))
        {
            failures.Add("api version header name is missing");
        }

        if (string.IsNullOrWhiteSpace(options.QueryParameterName))
        {
            failures.Add("api version query parameter name is missing");
        }

        if (options.SupportedVersions == null || options.SupportedVersions.Count == 0)
        {
            failures.Add("supported api versions are missing");
            return failures;
        }

        string[] supportedVersions = options.SupportedVersions
            .Select(NormalizeVersion)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (supportedVersions.Length == 0)
        {
            failures.Add("supported api versions are missing");
            return failures;
        }

        string defaultVersion = NormalizeVersion(options.DefaultVersion);
        if (string.IsNullOrWhiteSpace(defaultVersion))
        {
            failures.Add("default api version is missing");
            return failures;
        }

        if (!supportedVersions.Contains(defaultVersion, StringComparer.OrdinalIgnoreCase))
        {
            failures.Add("default api version is not in supported versions");
        }

        return failures;
    }

    private static string NormalizeVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return string.Empty;
        }

        string candidate = version.Trim();
        if (candidate.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            candidate = candidate[1..];
        }

        if (!candidate.Contains('.', StringComparison.Ordinal))
        {
            candidate = $"{candidate}.0";
        }

        return candidate;
    }

    private async Task<bool> CanConnectDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_dbContext.Database.IsInMemory())
            {
                return true;
            }

            return await _dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            return false;
        }
    }

    private readonly record struct ReadinessFailure(string Severity, string Category, string Message);
}
