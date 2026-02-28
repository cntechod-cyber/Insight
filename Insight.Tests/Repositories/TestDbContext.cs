using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Insight.Tests.Repositories
{
    /// <summary>
    /// 用于测试的数据库上下文，使用内存数据库。
    /// </summary>
    public class TestDbContext : DbContext
    {
        /// <summary>
        /// 初始化测试数据库上下文。
        /// </summary>
        /// <param name="options">数据库上下文选项</param>
        public TestDbContext(DbContextOptions<TestDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// 测试实体集。
        /// </summary>
        public DbSet<TestEntity> TestEntities { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseInMemoryDatabase(Guid.NewGuid().ToString());
            }
        }
    }

    /// <summary>
    /// 用于测试的实体。
    /// </summary>
    public class TestEntity : BaseEntity
    {
        /// <summary>
        /// 实体名称。
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 实体描述。
        /// </summary>
        public string? Description { get; set; }
    }
}
