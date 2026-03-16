using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Repositories;
using Insight.Infrastructure.Services;
using Insight.Infrastructure.Services.BackgroundJobs;
using Insight.Infrastructure.Services.Integrity;
using Insight.Infrastructure.Services.Messaging;
using Insight.Infrastructure.Services.Security;
using Insight.Infrastructure.Services.Transaction;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Insight.Infrastructure.Extensions;

/// <summary>
/// 基础设施层依赖注入扩展类。
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 注册基础设施层相关服务。
    /// </summary>
    /// <param name="services">依赖注入服务集合。</param>
    /// <param name="configuration">应用配置对象。</param>
    /// <returns>服务集合实例。</returns>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // 注册内存缓存
        services.AddMemoryCache();

        // 读取并注册缓存提供程序配置
        CachingProviderSettings cachingProviderSettings = new();
        configuration.GetSection("Caching").Bind(cachingProviderSettings);
        services.AddSingleton(cachingProviderSettings);

        // 读取并注册功能开关配置
        FeatureFlagSettings featureFlagSettings = new();
        configuration.GetSection("FeatureFlags").Bind(featureFlagSettings);
        services.AddSingleton(featureFlagSettings);
        services.Configure<HardwareWatchdogOptions>(configuration.GetSection(HardwareWatchdogOptions.SectionName));
        services.Configure<HardwareIntegrityOptions>(configuration.GetSection(HardwareIntegrityOptions.SectionName));
        services.Configure<LicenseEntitlementOptions>(configuration.GetSection(LicenseEntitlementOptions.SectionName));
        services.Configure<LicenseCertificateOptions>(configuration.GetSection(LicenseCertificateOptions.SectionName));
        services.Configure<LicenseTokenProtectionOptions>(configuration.GetSection(LicenseTokenProtectionOptions.SectionName));
        services.Configure<ExternalLicenseAuthorityOptions>(configuration.GetSection(ExternalLicenseAuthorityOptions.SectionName));

        // 注册缓存相关服务
        services.AddSingleton<MemoryCacheService>();
        services.AddSingleton<ICacheService, SwitchableCacheService>();
        services.AddSingleton<ILicenseQueryCache, LicenseQueryCacheService>();
        services.AddSingleton<InMemoryFeatureFlagService>();
        services.AddSingleton<IFeatureFlagService, SwitchableFeatureFlagService>();

        // 注册文件完整性检查配置与服务
        services.Configure<FileIntegrityBaselineOptions>(configuration.GetSection(FileIntegrityBaselineOptions.SectionName));
        services.AddSingleton<IFileIntegrityChecker, FileIntegrityChecker>();
        services.AddSingleton<IServerHardwareBaselineStore, FileSystemServerHardwareBaselineStore>();
        services.AddSingleton<IHardwareProtectionSettingsStore, DbHardwareProtectionSettingsStore>();
        services.AddSingleton<IHardwareWatchdogStatusStore, InMemoryHardwareWatchdogStatusStore>();

        // 注册服务器硬件检测器服务
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IServerHardwareDetector, WindowsServerHardwareDetector>();
        }
        else
        {
            services.AddSingleton<IServerHardwareDetector, CrossPlatformServerHardwareDetector>();
        }

        // 获取数据库连接字符串并注册数据库上下文
        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("缺少必需配置：ConnectionStrings:DefaultConnection。");
        }
        services.Configure<AuditOutboxOptions>(configuration.GetSection("AuditOutbox"));
        services.Configure<AuditMessageQueueOptions>(configuration.GetSection(AuditMessageQueueOptions.SectionName));
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork, Insight.Infrastructure.Services.UnitOfWork.UnitOfWork>();
        services.AddScoped(typeof(Insight.Shared.Repositories.Interfaces.IRepository<,>), typeof(Repository<,>));
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();

        // 注册事务、密钥及分布式锁相关服务
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<IAdminKeyService, AdminKeyService>();
        services.AddSingleton<ILicenseCertificateVerifier, RsaLicenseCertificateVerifier>();
        services.AddHttpClient<IExternalLicenseAuthorityClient, ExternalLicenseAuthorityClient>((serviceProvider, httpClient) =>
        {
            ExternalLicenseAuthorityOptions options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExternalLicenseAuthorityOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                httpClient.BaseAddress = new Uri(options.BaseUrl);
            }

            httpClient.Timeout = TimeSpan.FromSeconds(Math.Max(3, options.TimeoutSeconds));
        });
        services.AddHttpClient<ILicenseIssuerClient, LicenseIssuerClient>((serviceProvider, httpClient) =>
        {
            ExternalLicenseAuthorityOptions options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExternalLicenseAuthorityOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                httpClient.BaseAddress = new Uri(options.BaseUrl);
            }

            httpClient.Timeout = TimeSpan.FromSeconds(Math.Max(3, options.TimeoutSeconds));
        });
        services.AddScoped<ILicenseEntitlementGuard, LicenseEntitlementGuard>();
        services.AddScoped<IRolePermissionChecker, RolePermissionChecker>();
        services.AddScoped<IUserPermissionSessionVersionStore, UserPermissionSessionVersionStore>();
        services.AddSingleton<ISystemProtectionStateStore, DbSystemProtectionStateStore>();
        services.AddSingleton<IRolePermissionSeedStatusStore, RolePermissionSeedStatusStore>();
        services.AddScoped<RolePermissionSeedInitializer>();
        services.AddScoped<UserIdentitySeedInitializer>();
        services.AddSingleton<IFailureCounter, InMemoryFailureCounter>();
        services.AddSingleton<InMemoryDistributedLock>();
        if (string.Equals(cachingProviderSettings.Provider, "Redis", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(cachingProviderSettings.RedisConnectionString))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(cachingProviderSettings.RedisConnectionString));
            services.AddSingleton<IRedisCacheService, RedisCacheService>();
            services.AddSingleton<IRedisDistributedLock, RedisDistributedLock>();
        }
        services.AddSingleton<IDistributedLock, SwitchableDistributedLock>();

        // 注册审计消息队列相关服务
        services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
        services.AddSingleton<InMemoryAuditOutboxMessageQueue>();
        services.AddSingleton<IAuditOutboxMessageConsumer>(
            serviceProvider => serviceProvider.GetRequiredService<InMemoryAuditOutboxMessageQueue>());
        services.AddSingleton<IRabbitMqPublisherTelemetry, RabbitMqPublisherTelemetry>();
        services.AddSingleton<IRabbitMqPublishExecutor, RabbitMqPublishExecutor>();
        services.AddSingleton<IRabbitMqAuditOutboxMessagePublisher, RabbitMqAuditOutboxMessagePublisher>();
        services.AddSingleton<IAuditOutboxMessagePublisher, SwitchableAuditOutboxMessagePublisher>();

        // 注册后台处理服务
        services.AddScoped<AuditOutboxProcessor>();
        services.AddHostedService<AuditOutboxWorker>();
        services.AddHostedService<AuditOutboxMessageDispatchWorker>();
        services.AddHostedService<HardwareWatchdogWorker>();

        return services;
    }
}
