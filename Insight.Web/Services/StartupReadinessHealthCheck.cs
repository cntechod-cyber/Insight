using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Insight.Infrastructure.Data;

namespace Insight.Web.Services;

/// <summary>
/// 启动就绪健康检查，验证关键依赖是否满足服务就绪条件。
/// </summary>
public sealed class StartupReadinessHealthCheck : IHealthCheck
{
    /// <summary>
    /// 配置提供器，用于读取连接字符串等配置。
    /// </summary>
    private readonly IConfiguration _configuration;
    /// <summary>
    /// 认证配置选项，用于校验 API Key 是否配置。
    /// </summary>
    private readonly HeaderAuthenticationOptions _authenticationOptions;
    /// <summary>
    /// 数据库上下文，用于验证数据库可用性。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化启动就绪健康检查实例。
    /// </summary>
    /// <param name="configuration">配置提供器</param>
    /// <param name="authenticationOptions">认证配置选项</param>
    /// <param name="dbContext">数据库上下文</param>
    public StartupReadinessHealthCheck(IConfiguration configuration, IOptions<HeaderAuthenticationOptions> authenticationOptions, AppDbContext dbContext)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _authenticationOptions = authenticationOptions?.Value ?? throw new ArgumentNullException(nameof(authenticationOptions));
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 执行健康检查并返回就绪状态结果。
    /// </summary>
    /// <param name="context">健康检查上下文</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>健康检查结果</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        List<string> failures = new();

        string? connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            failures.Add("connection string is missing");
        }

        if (string.IsNullOrWhiteSpace(_authenticationOptions.ApiKey))
        {
            failures.Add("authentication api key is missing");
        }

        if (!await CanConnectDatabaseAsync(cancellationToken))
        {
            failures.Add("database is not reachable");
        }

        if (failures.Count == 0)
        {
            return HealthCheckResult.Healthy("ready");
        }

        return HealthCheckResult.Unhealthy(string.Join("; ", failures));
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
}
