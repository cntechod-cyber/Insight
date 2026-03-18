using Insight.Infrastructure.Modules.Auth.Services;
using Insight.Infrastructure.Modules.PermissionManagement.Services;
using Insight.Infrastructure.Modules.UserProfileManagement.Services;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Core.Data.Services;

/// <summary>
/// 数据库初始化服务，负责创建数据库架构并补齐默认数据。
/// </summary>
public sealed class DatabaseInitializationService
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 角色权限种子初始化器。
    /// </summary>
    private readonly RolePermissionSeedInitializer _rolePermissionSeedInitializer;

    /// <summary>
    /// 初始用户种子初始化器。
    /// </summary>
    private readonly UserIdentitySeedInitializer _userIdentitySeedInitializer;

    /// <summary>
    /// 用户扩展资料种子初始化器。
    /// </summary>
    private readonly UserProfileSeedInitializer _userProfileSeedInitializer;

    /// <summary>
    /// 角色权限种子状态存储。
    /// </summary>
    private readonly IRolePermissionSeedStatusStore _rolePermissionSeedStatusStore;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<DatabaseInitializationService> _logger;

    /// <summary>
    /// 初始化数据库初始化服务实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="rolePermissionSeedInitializer">角色权限种子初始化器。</param>
    /// <param name="userIdentitySeedInitializer">初始用户种子初始化器。</param>
    /// <param name="userProfileSeedInitializer">用户扩展资料种子初始化器。</param>
    /// <param name="rolePermissionSeedStatusStore">角色权限种子状态存储。</param>
    /// <param name="logger">日志记录器。</param>
    public DatabaseInitializationService(
        AppDbContext dbContext,
        RolePermissionSeedInitializer rolePermissionSeedInitializer,
        UserIdentitySeedInitializer userIdentitySeedInitializer,
        UserProfileSeedInitializer userProfileSeedInitializer,
        IRolePermissionSeedStatusStore rolePermissionSeedStatusStore,
        ILogger<DatabaseInitializationService> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _rolePermissionSeedInitializer = rolePermissionSeedInitializer ?? throw new ArgumentNullException(nameof(rolePermissionSeedInitializer));
        _userIdentitySeedInitializer = userIdentitySeedInitializer ?? throw new ArgumentNullException(nameof(userIdentitySeedInitializer));
        _userProfileSeedInitializer = userProfileSeedInitializer ?? throw new ArgumentNullException(nameof(userProfileSeedInitializer));
        _rolePermissionSeedStatusStore = rolePermissionSeedStatusStore ?? throw new ArgumentNullException(nameof(rolePermissionSeedStatusStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 执行数据库架构与默认数据初始化。
    /// </summary>
    /// <param name="skipDataSeedOnStartup">是否跳过启动期默认数据写入。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task InitializeAsync(bool skipDataSeedOnStartup, CancellationToken cancellationToken = default)
    {
        bool databaseCreated = await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
        if (databaseCreated)
        {
            _logger.LogInformation("数据库不存在，已根据当前模型自动创建数据库架构。");
        }
        else
        {
            _logger.LogInformation("数据库已存在，跳过架构创建。");
        }

        if (skipDataSeedOnStartup)
        {
            _rolePermissionSeedStatusStore.Report("skipped", 0, "startup_skip_data_seed", 0);
            _logger.LogInformation("已按配置跳过启动期默认数据初始化。");
            return;
        }

        await _rolePermissionSeedInitializer.SeedAsync(cancellationToken);
        await _userIdentitySeedInitializer.SeedAsync(cancellationToken);
        await _userProfileSeedInitializer.SeedAsync(cancellationToken);
    }
}
