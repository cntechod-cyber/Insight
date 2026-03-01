using Microsoft.EntityFrameworkCore;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Transaction;
using Insight.Shared.UnitOfWork;
using Insight.Application.Interfaces;
using Insight.Application.Behaviors;
using Insight.Web.Extensions;

/// <summary>
/// 应用程序入口点
/// </summary>
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// AppDbContext skeleton (InMemory for dev skeleton). Replace with real provider in production.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "InsightDev";
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseInMemoryDatabase(connectionString));

// 注册事务管理器
builder.Services.AddScoped<ITransactionManager, TransactionManager>();

// 注册管道行为（顺序很重要）
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

var app = builder.Build();

// 全局异常处理中间件
app.UseGlobalExceptionMiddleware();

// Configure the HTTP request pipeline.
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
