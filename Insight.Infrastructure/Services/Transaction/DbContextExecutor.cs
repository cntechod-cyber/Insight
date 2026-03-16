using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.Transaction
{
    /// <summary>
    /// 数据库上下文执行器实现。
    /// </summary>
    internal class DbContextExecutor : IAsyncExecutor
    {
        /// <summary>
        /// 实体框架数据库上下文。
        /// </summary>
        private readonly DbContext _dbContext;

        /// <summary>
        /// 初始化数据库上下文执行器实例。
        /// </summary>
        /// <param name="dbContext">实体框架数据库上下文</param>
        public DbContextExecutor(DbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// 异步执行指定的操作，使用执行策略处理重试。
        /// </summary>
        /// <typeparam name="TResult">操作结果类型</typeparam>
        /// <param name="operation">要执行的操作</param>
        /// <returns>表示异步操作的结果</returns>
        public async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> operation)
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(operation);
        }
    }
}


