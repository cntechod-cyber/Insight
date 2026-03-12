using Insight.Application.Behaviors;
using Insight.Application.Extensions;
using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Extensions;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Security;
using Insight.Web.Extensions;
using Insight.Web.Services.Alerting;
using Insight.Web.Services.Authentication;
using Insight.Web.Services.Context;
using Insight.Web.Services.Filters;
using Insight.Web.Services.HealthChecks;
using Insight.Web.Services.Notifications;
using Insight.Web.Services.Notifications.Interfaces;
using Insight.Web.Services.Options;
using Insight.Web.Services.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Threading.RateLimiting;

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
    options.OperationFilter<SwaggerHeaderOperationFilter>();
});
builder.Services.AddHealthChecks()
    .AddCheck<StartupReadinessHealthCheck>("startup_readiness", tags: new[] { "ready" })
    .AddCheck<RabbitMqPublisherHealthCheck>("rabbitmq_publisher", tags: new[] { "ready" });
ApiVersioningOptions apiVersioningOptions = new();
builder.Configuration.GetSection(ApiVersioningOptions.SectionName).Bind(apiVersioningOptions);
builder.Services.AddSingleton(apiVersioningOptions);
StartupSecurityOptions startupSecurityOptions = new();
builder.Configuration.GetSection(StartupSecurityOptions.SectionName).Bind(startupSecurityOptions);
builder.Services.AddSingleton(startupSecurityOptions);
GatewayRateLimitingOptions gatewayRateLimitingOptions = new();
builder.Configuration.GetSection(GatewayRateLimitingOptions.SectionName).Bind(gatewayRateLimitingOptions);
builder.Services.AddSingleton(gatewayRateLimitingOptions);
OpenTelemetryOptions openTelemetryOptions = new();
builder.Configuration.GetSection(OpenTelemetryOptions.SectionName).Bind(openTelemetryOptions);
builder.Services.AddSingleton(openTelemetryOptions);
AlertingOptions alertingOptions = new();
builder.Configuration.GetSection(AlertingOptions.SectionName).Bind(alertingOptions);
builder.Services.AddSingleton(alertingOptions);
if (openTelemetryOptions.Enabled)
{
    var openTelemetryBuilder = builder.Services.AddOpenTelemetry();
    openTelemetryBuilder.ConfigureResource(resourceBuilder =>
    {
        resourceBuilder.AddService(openTelemetryOptions.ServiceName, serviceVersion: openTelemetryOptions.ServiceVersion);
    });
    if (openTelemetryOptions.EnableTracing)
    {
        openTelemetryBuilder.WithTracing(tracerProviderBuilder =>
        {
            tracerProviderBuilder
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(
                    openTelemetryOptions.TraceSamplingRatio >= 0d && openTelemetryOptions.TraceSamplingRatio <= 1d
                        ? openTelemetryOptions.TraceSamplingRatio
                        : 1d)));
            if (openTelemetryOptions.UseConsoleExporter)
            {
                tracerProviderBuilder.AddConsoleExporter();
            }

            if (openTelemetryOptions.UseOtlpExporter)
            {
                tracerProviderBuilder.AddOtlpExporter(options =>
                {
                    options.Endpoint = new Uri(openTelemetryOptions.OtlpEndpoint);
                    options.Protocol = string.Equals(openTelemetryOptions.OtlpProtocol, "http/protobuf", StringComparison.OrdinalIgnoreCase)
                        ? OtlpExportProtocol.HttpProtobuf
                        : OtlpExportProtocol.Grpc;
                });
            }

        });
    }

    if (openTelemetryOptions.EnableMetrics)
    {
        openTelemetryBuilder.WithMetrics(meterProviderBuilder =>
        {
            meterProviderBuilder
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter("Insight.RabbitMqPublisher")
                .AddMeter("Insight.Cache");
            if (openTelemetryOptions.UseConsoleExporter)
            {
                meterProviderBuilder.AddConsoleExporter();
            }

            if (openTelemetryOptions.UseOtlpExporter)
            {
                meterProviderBuilder.AddOtlpExporter(options =>
                {
                    options.Endpoint = new Uri(openTelemetryOptions.OtlpEndpoint);
                    options.Protocol = string.Equals(openTelemetryOptions.OtlpProtocol, "http/protobuf", StringComparison.OrdinalIgnoreCase)
                        ? OtlpExportProtocol.HttpProtobuf
                        : OtlpExportProtocol.Grpc;
                });
            }
        });
    }
}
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

        string ipKey = ClientIpResolver.Resolve(httpContext) ?? "unknown";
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
// 添加请求上下文访问器服务
builder.Services.AddScoped<IRequestContextAccessor, HttpRequestContextAccessor>();
builder.Services.AddScoped<IClientIpAccessor, HttpClientIpAccessor>();
builder.Services.AddSingleton<IUserSessionNotificationHub, UserSessionNotificationHub>();
// 绑定 HTTP 头认证选项
builder.Services.Configure<HeaderAuthenticationOptions>(builder.Configuration.GetSection(HeaderAuthenticationOptions.SectionName));
builder.Services.Configure<AuthSecurityOptions>(builder.Configuration.GetSection("AuthSecurity"));
builder.Services.Configure<SsoOptions>(builder.Configuration.GetSection("Sso"));
builder.Services.AddSingleton<StartupSecurityConfigurationValidator>();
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
builder.Services.AddApplicationServices(typeof(ICommandBus).Assembly, typeof(AppDbContext).Assembly, typeof(Insight.Web.Controllers.Api.AuthController).Assembly);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddHostedService<OperationalAlertingWorker>();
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
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    static string? TryResolveConfigurationPath(object provider)
    {
        var sourceProperty = provider.GetType().GetProperty("Source");
        if (sourceProperty == null)
        {
            return null;
        }

        object? source = sourceProperty.GetValue(provider);
        if (source == null)
        {
            return null;
        }

        var pathProperty = source.GetType().GetProperty("Path");
        return pathProperty?.GetValue(source)?.ToString();
    }
    if (builder.Configuration is IConfigurationRoot configurationRoot)
    {
        string[] configurationProviders = configurationRoot.Providers
            .Select(provider =>
            {
                string? providerPath = TryResolveConfigurationPath(provider);
                if (!string.IsNullOrWhiteSpace(providerPath))
                {
                    return providerPath;
                }

                return provider.ToString() ?? provider.GetType().FullName ?? "unknown";
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (configurationProviders.Length > 0)
        {
            logger.LogInformation("配置文件来源: {Providers}", string.Join(", ", configurationProviders));
        }

        HashSet<string> sensitiveKeywords = new(StringComparer.OrdinalIgnoreCase)
        {
            "api_key",
            "secret",
            "password",
            "token",
            "connectionstring",
            "connection_string"
        };
        KeyValuePair<string, string?>[] configurationValues = configurationRoot
            .AsEnumerable()
            .Where(item => !string.IsNullOrWhiteSpace(item.Key))
            .Select(item =>
            {
                string key = item.Key;
                string? value = item.Value;
                bool isSensitive = sensitiveKeywords.Any(keyword => key.Contains(keyword, StringComparison.OrdinalIgnoreCase));
                return isSensitive ? new KeyValuePair<string, string?>(key, "***") : item;
            })
            .ToArray();
        if (configurationValues.Length > 0)
        {
            string configPayload = string.Join("; ", configurationValues.Select(item => $"{item.Key}={item.Value}"));
            logger.LogInformation("配置内容: {Configuration}", configPayload);
        }
    }
    var startupSecurityConfigurationValidator = scope.ServiceProvider.GetRequiredService<StartupSecurityConfigurationValidator>();
    var rolePermissionSeedInitializer = scope.ServiceProvider.GetRequiredService<RolePermissionSeedInitializer>();
    var userIdentitySeedInitializer = scope.ServiceProvider.GetRequiredService<UserIdentitySeedInitializer>();
    var rolePermissionSeedStatusStore = scope.ServiceProvider.GetRequiredService<IRolePermissionSeedStatusStore>();
    startupSecurityConfigurationValidator.Validate();
    string[] pendingMigrations = Array.Empty<string>();
    bool applyMigrationsOnStartup = builder.Configuration.GetValue<bool>("Startup:ApplyMigrationsOnStartup");
    bool failOnPendingMigrations = builder.Configuration.GetValue<bool>("Startup:FailOnPendingMigrations");
    if (applyMigrationsOnStartup)
    {
        dbContext.Database.Migrate();
    }
    else
    {
        pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToArray();
        if (pendingMigrations.Any())
        {
            string pendingMigrationMessage = string.Join(", ", pendingMigrations);
            logger.LogWarning("Pending database migrations detected: {Migrations}", pendingMigrationMessage);
            if (failOnPendingMigrations && !app.Environment.IsDevelopment())
            {
                throw new InvalidOperationException($"pending database migrations detected: {pendingMigrationMessage}");
            }
        }
    }

    if (!pendingMigrations.Any())
    {
        await rolePermissionSeedInitializer.SeedAsync();
        await userIdentitySeedInitializer.SeedAsync();
    }
    else
    {
        rolePermissionSeedStatusStore.Report("skipped", 0, "pending_migrations", 0);
    }
    var seedSnapshot = rolePermissionSeedStatusStore.GetSnapshot();
    logger.LogInformation(
        "角色权限种子状态：State={State}, AddedCount={AddedCount}, Reason={Reason}, DurationMs={DurationMs}",
        seedSnapshot.State,
        seedSnapshot.AddedCount,
        seedSnapshot.Reason,
        seedSnapshot.DurationMs);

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
    app.UseSwagger(options =>
    {
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
    });
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "swagger";
        options.SwaggerEndpoint("v1/swagger.json", "Insight API v1");
    });
}
// 添加路由中间件
app.UseRouting();
app.UseApiVersioningMiddleware();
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
