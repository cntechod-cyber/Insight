using Insight.Application.Behaviors;
using Insight.Application.Extensions;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services;
using Insight.Infrastructure.Transaction;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.UnitOfWork;
using Insight.Web.Extensions;
using Insight.Web.Services;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// 应用程序入口点
/// </summary>
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICacheService, MemoryCacheService>();
builder.Services.AddScoped<IRequestContextAccessor, HttpRequestContextAccessor>();
builder.Services.AddApplicationServices(typeof(Program).Assembly, typeof(ServiceCollectionExtensions).Assembly);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "InsightDev";
builder.Services.Configure<AuditOutboxOptions>(builder.Configuration.GetSection("AuditOutbox"));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase(connectionString));
builder.Services.AddScoped<ITransactionManager, TransactionManager>();
builder.Services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
builder.Services.AddScoped<AuditOutboxProcessor>();
builder.Services.AddHostedService<AuditOutboxWorker>();

builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

var app = builder.Build();

app.UseGlobalExceptionMiddleware();

// 配置 HTTP 请求管道
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
