using Insight.Application.Core.Behaviors;
using Insight.Application.Core.DependencyInjection;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Core.DependencyInjection;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Web.Core.Extensions;
using Insight.Web.Core.Observability;
using Insight.Web.Services.Authentication;
using Insight.Web.Services.Context;
using Insight.Web.Services.Filters;
using Insight.Web.Services.HealthChecks;
using Insight.Web.Services.Notifications;
using Insight.Web.Services.Notifications.Interfaces;
using Insight.Web.Core.Observability;
using Insight.Web.Core.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Threading.RateLimiting;

/// <summary>
/// 搴旂敤绋嬪簭鍏ュ彛鐐?
/// </summary>
var builder = WebApplication.CreateBuilder(args);
// 娣诲姞鎺у埗鍣ㄦ湇鍔?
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
// 娣诲姞 HTTP 涓婁笅鏂囪闂櫒鏈嶅姟
builder.Services.AddHttpContextAccessor();
// 娣诲姞璇锋眰涓婁笅鏂囪闂櫒鏈嶅姟
builder.Services.AddScoped<IRequestContextAccessor, HttpRequestContextAccessor>();
builder.Services.AddScoped<IClientIpAccessor, HttpClientIpAccessor>();
builder.Services.AddSingleton<IUserSessionNotificationHub, UserSessionNotificationHub>();
// 缁戝畾 HTTP 澶磋璇侀€夐」
builder.Services.Configure<HeaderAuthenticationOptions>(builder.Configuration.GetSection(HeaderAuthenticationOptions.SectionName));
builder.Services.Configure<HeaderAuthenticationOptions>(
    HeaderAuthenticationOptions.SchemeName,
    builder.Configuration.GetSection(HeaderAuthenticationOptions.SectionName));
builder.Services.Configure<AuthSecurityOptions>(builder.Configuration.GetSection("AuthSecurity"));
builder.Services.Configure<SsoOptions>(builder.Configuration.GetSection("Sso"));
builder.Services.AddSingleton<StartupSecurityConfigurationValidator>();
// 娣诲姞 HTTP 澶磋璇佹湇鍔?
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = HeaderAuthenticationOptions.SchemeName;
        options.DefaultChallengeScheme = HeaderAuthenticationOptions.SchemeName;
    })
    .AddScheme<HeaderAuthenticationOptions, HeaderAuthenticationHandler>(HeaderAuthenticationOptions.SchemeName, _ => { });
builder.Services.AddAuthorization();
// 娣诲姞搴旂敤鏈嶅姟
builder.Services.AddApplicationServices(typeof(ICommandBus).Assembly, typeof(AppDbContext).Assembly, typeof(Insight.Web.Modules.Auth.Controllers.Api.AuthController).Assembly);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddHostedService<OperationalAlertingWorker>();
// 娣诲姞绠￠亾琛屼负鏈嶅姟
// 璁よ瘉琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
// 鎺堟潈琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
//
// 闄愭祦琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
// 纭欢淇濇姢琛屼负
// 鏁版嵁楠岃瘉琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
// 瀹¤琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
// 骞傜瓑鎬ц涓?
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
// 浜嬪姟琛屼负
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
// 
var app = builder.Build();
// 娣诲姞鍏ㄥ眬寮傚父涓棿浠?
app.UseGlobalExceptionMiddleware();

await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var readinessCheck = new StartupReadinessHealthCheck(
        scope.ServiceProvider.GetRequiredService<IConfiguration>(),
        scope.ServiceProvider.GetRequiredService<IOptions<HeaderAuthenticationOptions>>(),
        dbContext,
        scope.ServiceProvider,
        scope.ServiceProvider.GetRequiredService<ApiVersioningOptions>());
    HealthCheckResult readinessResult = await readinessCheck.CheckHealthAsync(new HealthCheckContext());
    if (readinessResult.Status == HealthStatus.Healthy)
    {
        logger.LogInformation("閰嶇疆鍚堣妫€鏌ラ€氳繃");
    }
    else
    {
        logger.LogWarning("閰嶇疆鍚堣妫€鏌ュけ璐? {Description}", readinessResult.Description);
    }
    var startupSecurityConfigurationValidator = scope.ServiceProvider.GetRequiredService<StartupSecurityConfigurationValidator>();
    var rolePermissionSeedInitializer = scope.ServiceProvider.GetRequiredService<RolePermissionSeedInitializer>();
    var userIdentitySeedInitializer = scope.ServiceProvider.GetRequiredService<UserIdentitySeedInitializer>();
    var rolePermissionSeedStatusStore = scope.ServiceProvider.GetRequiredService<IRolePermissionSeedStatusStore>();
    bool skipDataSeedOnStartup = builder.Configuration.GetValue<bool>("Startup:SkipDataSeedOnStartup");
    startupSecurityConfigurationValidator.Validate();
    string[] pendingMigrations = Array.Empty<string>();
    bool applyMigrationsOnStartup = builder.Configuration.GetValue<bool>("Startup:ApplyMigrationsOnStartup");
    bool failOnPendingMigrations = builder.Configuration.GetValue<bool>("Startup:FailOnPendingMigrations");
    string[] definedMigrations = dbContext.Database.GetMigrations().ToArray();
    if (applyMigrationsOnStartup)
    {
        if (definedMigrations.Any())
        {
            dbContext.Database.Migrate();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
    }
    else
    {
        if (definedMigrations.Any())
        {
            pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToArray();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
            pendingMigrations = Array.Empty<string>();
        }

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

    if (skipDataSeedOnStartup)
    {
        rolePermissionSeedStatusStore.Report("skipped", 0, "startup_skip_data_seed", 0);
    }
    else if (!pendingMigrations.Any())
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
        "瑙掕壊鏉冮檺绉嶅瓙鐘舵€侊細State={State}, AddedCount={AddedCount}, Reason={Reason}, DurationMs={DurationMs}",
        seedSnapshot.State,
        seedSnapshot.AddedCount,
        seedSnapshot.Reason,
        seedSnapshot.DurationMs);

    
}

// 閰嶇疆 HTTP 璇锋眰绠￠亾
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
// 娣诲姞璺敱涓棿浠?
app.UseRouting();
app.UseApiVersioningMiddleware();
app.UseRateLimiter();
// 娣诲姞 HTTP 澶磋璇佷腑闂翠欢
app.UseAuthentication();
// 娣诲姞鎺堟潈涓棿浠?
app.UseAuthorization();
// 娣诲姞闈欐€佽祫婧愪腑闂翠欢
app.MapStaticAssets();
// 娣诲姞鍋ュ悍妫€鏌ヨ矾鐢变腑闂翠欢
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
// 娣诲姞鎺у埗鍣ㄨ矾鐢变腑闂翠欢 
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
// 杩愯搴旂敤
app.Run();



