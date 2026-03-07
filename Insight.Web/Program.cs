using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;
using Insight.Application.Behaviors;
using Insight.Application.Extensions;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Insight.Infrastructure.Transaction;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.UnitOfWork;
using Insight.Web.Extensions;
using Insight.Web.Services;

/// <summary>
/// 应用程序入口点
/// </summary>
var builder = WebApplication.CreateBuilder(args);
// 添加控制器服务
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Insight API",
        Version = "v1"
    });
    options.AddSecurityDefinition(HeaderAuthenticationOptions.SchemeName, new OpenApiSecurityScheme
    {
        Name = "X-Auth-Key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = HeaderAuthenticationOptions.SchemeName
                }
            },
            Array.Empty<string>()
        }
    });
    options.OperationFilter<SwaggerHeaderOperationFilter>();
});
builder.Services.AddHealthChecks()
    .AddCheck<StartupReadinessHealthCheck>("startup_readiness", tags: new[] { "ready" });
GatewayRateLimitingOptions gatewayRateLimitingOptions = new();
builder.Configuration.GetSection(GatewayRateLimitingOptions.SectionName).Bind(gatewayRateLimitingOptions);
builder.Services.AddSingleton(gatewayRateLimitingOptions);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    if (!gatewayRateLimitingOptions.Enabled)
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
            RateLimitPartition.GetNoLimiter("gateway-rate-limit-disabled"));
        return;
    }

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        if (!httpContext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            return RateLimitPartition.GetNoLimiter("non-api");
        }

        string ipKey = ResolveClientIp(httpContext) ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ipKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = gatewayRateLimitingOptions.PermitLimit,
            Window = TimeSpan.FromSeconds(gatewayRateLimitingOptions.WindowSeconds),
            QueueLimit = gatewayRateLimitingOptions.QueueLimit,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        });
    });
});
// 添加 HTTP 上下文访问器服务
builder.Services.AddHttpContextAccessor();
// 添加内存缓存服务
builder.Services.AddMemoryCache();
// 绑定缓存提供程序设置
CachingProviderSettings cachingProviderSettings = new();
builder.Configuration.GetSection("Caching").Bind(cachingProviderSettings);
builder.Services.AddSingleton(cachingProviderSettings);
// 绑定功能开关设置
FeatureFlagSettings featureFlagSettings = new();
// 绑定功能开关设置
builder.Configuration.GetSection("FeatureFlags").Bind(featureFlagSettings);
// 添加功能开关服务
builder.Services.AddSingleton(featureFlagSettings);
// 添加缓存服务
builder.Services.AddSingleton<MemoryCacheService>();
// 添加可切换缓存服务
builder.Services.AddSingleton<ICacheService, SwitchableCacheService>();
// 添加功能开关服务
builder.Services.AddSingleton<InMemoryFeatureFlagService>();
// 添加功能开关服务
builder.Services.AddSingleton<IFeatureFlagService, SwitchableFeatureFlagService>();
// 添加请求上下文访问器服务
builder.Services.AddScoped<IRequestContextAccessor, HttpRequestContextAccessor>();
builder.Services.AddScoped<IClientIpAccessor, HttpClientIpAccessor>();
// 绑定 HTTP 头认证选项
builder.Services.Configure<HeaderAuthenticationOptions>(builder.Configuration.GetSection(HeaderAuthenticationOptions.SectionName));
builder.Services.Configure<FileIntegrityBaselineOptions>(builder.Configuration.GetSection(FileIntegrityBaselineOptions.SectionName));
builder.Services.AddSingleton<IFileIntegrityChecker, FileIntegrityChecker>();
// 添加 HTTP 头认证服务
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = HeaderAuthenticationOptions.SchemeName;
        options.DefaultChallengeScheme = HeaderAuthenticationOptions.SchemeName;
    })
    .AddScheme<HeaderAuthenticationOptions, HeaderAuthenticationHandler>(HeaderAuthenticationOptions.SchemeName, _ => { });
builder.Services.AddAuthorization();
// 添加应用服务
builder.Services.AddApplicationServices(typeof(Program).Assembly, typeof(ServiceCollectionExtensions).Assembly);
// 添加数据库上下文服务
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=insight.db";
// 添加审计 Outbox 选项
builder.Services.Configure<AuditOutboxOptions>(builder.Configuration.GetSection("AuditOutbox"));
builder.Services.Configure<AuditMessageQueueOptions>(builder.Configuration.GetSection(AuditMessageQueueOptions.SectionName));
// 添加数据库上下文服务
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));
// 添加事务管理器服务
builder.Services.AddScoped<ITransactionManager, TransactionManager>();
// 添加管理员密钥校验服务
builder.Services.AddScoped<IAdminKeyService, AdminKeyService>();
// 添加失败计数器服务（默认内存实现）
builder.Services.AddSingleton<IFailureCounter, InMemoryFailureCounter>();
// 添加分布式锁服务（默认内存实现）
builder.Services.AddSingleton<InMemoryDistributedLock>();
builder.Services.AddSingleton<IDistributedLock, SwitchableDistributedLock>();
// 添加审计 Outbox 写入器服务
builder.Services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
builder.Services.AddSingleton<InMemoryAuditOutboxMessageQueue>();
builder.Services.AddSingleton<IAuditOutboxMessageConsumer>(serviceProvider =>
    serviceProvider.GetRequiredService<InMemoryAuditOutboxMessageQueue>());
builder.Services.AddSingleton<IRabbitMqPublishExecutor, RabbitMqPublishExecutor>();
builder.Services.AddSingleton<IRabbitMqAuditOutboxMessagePublisher, RabbitMqAuditOutboxMessagePublisher>();
builder.Services.AddSingleton<IAuditOutboxMessagePublisher, SwitchableAuditOutboxMessagePublisher>();
// 添加审计 Outbox 处理器服务
builder.Services.AddScoped<AuditOutboxProcessor>();
// 添加审计 Outbox 工作服务
builder.Services.AddHostedService<AuditOutboxWorker>();
builder.Services.AddHostedService<AuditOutboxMessageDispatchWorker>();
// 添加管道行为服务
// 认证行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
// 授权行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
// 限流行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
// 硬件保护行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));
// 数据验证行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
// 审计行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
// 幂等性行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
// 事务行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
// 
var app = builder.Build();
// 添加全局异常中间件
app.UseGlobalExceptionMiddleware();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
    var fileIntegrityOptions = scope.ServiceProvider.GetRequiredService<IOptions<FileIntegrityBaselineOptions>>().Value;
    var fileIntegrityChecker = scope.ServiceProvider.GetRequiredService<IFileIntegrityChecker>();
    var integrityResult = await fileIntegrityChecker.CheckAsync();
    if (!integrityResult.IsValid)
    {
        string details = string.Join("; ", integrityResult.Issues
            .Take(fileIntegrityOptions.MaxReportedIssues)
            .Select(x => $"{x.FilePath}:{x.Reason}"));
        if (fileIntegrityOptions.FailStartupOnIntegrityViolation)
        {
            throw new InvalidOperationException($"file integrity check failed: {details}");
        }

        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning("file integrity check failed: {Details}", details);
    }
}

// 配置 HTTP 请求管道
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// 添加路由中间件
app.UseRouting();
app.UseRateLimiter();
// 添加 HTTP 头认证中间件
app.UseAuthentication();
// 添加授权中间件
app.UseAuthorization();
// 添加静态资源中间件
app.MapStaticAssets();
// 添加健康检查路由中间件
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
});
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
});
// 添加控制器路由中间件 
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
// 运行应用
app.Run();

/// <summary>
/// 用于测试宿主的程序入口类型。
/// </summary>
public partial class Program
{
    internal static string? ResolveClientIp(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
        {
            string[] items = forwardedFor.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (items.Length > 0 && !string.IsNullOrWhiteSpace(items[0]))
            {
                return items[0];
            }
        }

        if (context.Request.Headers.TryGetValue("X-Real-IP", out var realIp))
        {
            string value = realIp.ToString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }
}
