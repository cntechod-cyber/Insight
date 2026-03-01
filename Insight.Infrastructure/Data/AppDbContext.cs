using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Data
{
    /// <summary>
    /// 应用程序数据库上下文，管理实体与数据库的映射关系。
    /// </summary>
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// 初始化数据库上下文实例。
        /// </summary>
        /// <param name="options">数据库上下文配置选项</param>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // TODO: Add DbSet<TEntity> properties according to the domain model, e.g.
        // public DbSet<License> Licenses { get; set; }
    }
}
