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

// 添加控制器服务
builder.Services.AddControllersWithViews();
// 配置数据库上下文
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "InsightDev";
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseInMemoryDatabase(connectionString));
// 注册事务管理器
builder.Services.AddScoped<ITransactionManager, TransactionManager>();

// 注册管道行为（顺序很重要）
// 添加认证行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
// 添加授权行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
// 添加速率限制行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
// 添加硬件保护行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));
// 添加数据验证行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
// 添加审计行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
// 添加幂等性行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
// 添加事务行为
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

var app = builder.Build();

// 全局异常处理中间件
app.UseGlobalExceptionMiddleware();

// 配置 HTTP 请求管道
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
// 添加路由中间件
app.UseRouting();
// 添加授权中间件
app.UseAuthorization();
// 添加静态文件中间件
app.MapStaticAssets();
// 添加控制器路由中间件
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
