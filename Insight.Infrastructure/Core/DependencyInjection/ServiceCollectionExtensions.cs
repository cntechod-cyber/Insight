using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Core.Data.Services;
using Insight.Infrastructure.Core.Repositories;
using Insight.Infrastructure.Core.Resilience.Options;
using Insight.Infrastructure.Modules.AuditOutbox.Interfaces;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.UserProfileManagement.Services;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Insight.Infrastructure.Core.DependencyInjection;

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
        services.AddMemoryCache();

        CachingProviderSettings cachingProviderSettings = new();
        configuration.GetSection("Caching").Bind(cachingProviderSettings);
        services.AddSingleton(cachingProviderSettings);

        FeatureFlagSettings featureFlagSettings = new();
        configuration.GetSection("FeatureFlags").Bind(featureFlagSettings);
        services.AddSingleton(featureFlagSettings);
        services.Configure<SystemProtectionAutomationOptions>(configuration.GetSection(SystemProtectionAutomationOptions.SectionName));

        services.AddSingleton<MemoryCacheService>();
        services.AddSingleton<ICacheService, SwitchableCacheService>();
        services.AddSingleton<InMemoryFeatureFlagService>();
        services.AddSingleton<IFeatureFlagService, SwitchableFeatureFlagService>();

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IServerHardwareDetector, WindowsServerHardwareDetector>();
        }
        else
        {
            services.AddSingleton<IServerHardwareDetector, CrossPlatformServerHardwareDetector>();
        }

        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("缺少必需配置：ConnectionStrings:DefaultConnection。");
        }

        services.Configure<AuditOutboxOptions>(configuration.GetSection("AuditOutbox"));
        services.Configure<AuditMessageQueueOptions>(configuration.GetSection(AuditMessageQueueOptions.SectionName));
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<DatabaseInitializationService>();
        services.AddScoped<IUnitOfWork, Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork>();
        services.AddScoped(typeof(Insight.Shared.Repositories.Interfaces.IRepository<,>), typeof(Repository<,>));
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();

        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<IAdminKeyService, AdminKeyService>();
        services.AddScoped<IRolePermissionChecker, RolePermissionChecker>();
        services.AddScoped<IUserPermissionSessionVersionStore, UserPermissionSessionVersionStore>();
        services.AddSingleton<ISystemProtectionStateStore, DbSystemProtectionStateStore>();
        services.AddSingleton<ISystemProtectionSignalSink, SystemProtectionSignalCoordinator>();
        services.AddSingleton<ISystemProtectionModeExecutor, RulesBasedSystemProtectionModeExecutor>();
        services.AddSingleton<IRuntimeComponentHealthRegistry, InMemoryRuntimeComponentHealthRegistry>();
        services.AddSingleton<IRuntimeProtectionEventStore, InMemoryRuntimeProtectionEventStore>();
        services.AddSingleton<IModuleProtectionStateStore, InMemoryModuleProtectionStateStore>();
        services.AddSingleton<IComponentRecoveryRegistry, InMemoryComponentRecoveryRegistry>();
        services.AddSingleton<IComponentRecoveryExecutor, ComponentRecoveryExecutor>();
        services.AddSingleton<ISystemSecurityDetectionStore, InMemorySystemSecurityDetectionStore>();
        services.AddSingleton<ISystemIntegrityPolicyAuditStore, InMemorySystemIntegrityPolicyAuditStore>();
        services.AddSingleton<IRolePermissionSeedStatusStore, RolePermissionSeedStatusStore>();
        services.AddScoped<RolePermissionSeedInitializer>();
        services.AddScoped<UserIdentitySeedInitializer>();
        services.AddScoped<UserProfileSeedInitializer>();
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

        services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
        services.AddSingleton<InMemoryAuditOutboxMessageQueue>();
        services.AddSingleton<IAuditOutboxMessageConsumer>(
            serviceProvider => serviceProvider.GetRequiredService<InMemoryAuditOutboxMessageQueue>());
        services.AddSingleton<IRabbitMqPublisherTelemetry, RabbitMqPublisherTelemetry>();
        services.AddSingleton<IRabbitMqPublishExecutor, RabbitMqPublishExecutor>();
        services.AddSingleton<IRabbitMqAuditOutboxMessagePublisher, RabbitMqAuditOutboxMessagePublisher>();
        services.AddSingleton<IAuditOutboxMessagePublisher, SwitchableAuditOutboxMessagePublisher>();

        services.AddScoped<AuditOutboxProcessor>();
        services.AddHostedService<AuditOutboxWorker>();
        services.AddHostedService<AuditOutboxMessageDispatchWorker>();
        return services;
    }
}



