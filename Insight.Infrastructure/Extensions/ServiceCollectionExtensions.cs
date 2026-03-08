using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Insight.Infrastructure.Services.BackgroundJobs;
using Insight.Infrastructure.Services.Integrity;
using Insight.Infrastructure.Services.Messaging;
using Insight.Infrastructure.Services.Security;
using Insight.Infrastructure.Transaction;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.UnitOfWork;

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
        services.AddMemoryCache();

        CachingProviderSettings cachingProviderSettings = new();
        configuration.GetSection("Caching").Bind(cachingProviderSettings);
        services.AddSingleton(cachingProviderSettings);

        FeatureFlagSettings featureFlagSettings = new();
        configuration.GetSection("FeatureFlags").Bind(featureFlagSettings);
        services.AddSingleton(featureFlagSettings);

        services.AddSingleton<MemoryCacheService>();
        services.AddSingleton<ICacheService, SwitchableCacheService>();
        services.AddSingleton<InMemoryFeatureFlagService>();
        services.AddSingleton<IFeatureFlagService, SwitchableFeatureFlagService>();

        services.Configure<FileIntegrityBaselineOptions>(configuration.GetSection(FileIntegrityBaselineOptions.SectionName));
        services.AddSingleton<IFileIntegrityChecker, FileIntegrityChecker>();

        string connectionString = configuration.GetConnectionString("DefaultConnection") ?? "Data Source=insight.db";
        services.Configure<AuditOutboxOptions>(configuration.GetSection("AuditOutbox"));
        services.Configure<AuditMessageQueueOptions>(configuration.GetSection(AuditMessageQueueOptions.SectionName));
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<IAdminKeyService, AdminKeyService>();
        services.AddSingleton<IFailureCounter, InMemoryFailureCounter>();
        services.AddSingleton<InMemoryDistributedLock>();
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
