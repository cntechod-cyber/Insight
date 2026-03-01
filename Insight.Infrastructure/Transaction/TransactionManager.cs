using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Insight.Shared.UnitOfWork;
using Insight.Infrastructure.Data;

namespace Insight.Infrastructure.Transaction
{
    /// <summary>
    /// 事务管理器实现，基于 Entity Framework Core。
    /// </summary>
    public class TransactionManager : ITransactionManager
    {
        /// <summary>
        /// 应用程序数据库上下文。
        /// </summary>
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// 当前活动的事务（如果存在）。
        /// </summary>
        private IDbContextTransaction? _currentTransaction;

        /// <summary>
        /// 初始化事务管理器实例。
        /// </summary>
        /// <param name="dbContext">应用程序数据库上下文</param>
        public TransactionManager(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// 异步开始事务，将创建一个新的数据库事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        /// <exception cref="InvalidOperationException">当事务已在进行中时抛出</exception>
        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_currentTransaction != null)
            {
                throw new InvalidOperationException("事务已在进行中，无法重复开始。");
            }

            _currentTransaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        /// <summary>
        /// 异步提交当前活动的事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        /// <exception cref="InvalidOperationException">当没有活动的事务时抛出</exception>
        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_currentTransaction == null)
            {
                throw new InvalidOperationException("没有活动的事务可供提交。");
            }

            try
            {
                await _currentTransaction.CommitAsync(cancellationToken);
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        /// <summary>
        /// 异步回滚当前活动的事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        /// <exception cref="InvalidOperationException">当没有活动的事务时抛出</exception>
        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_currentTransaction == null)
            {
                throw new InvalidOperationException("没有活动的事务可供回滚。");
            }

            try
            {
                await _currentTransaction.RollbackAsync(cancellationToken);
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        /// <summary>
        /// 异步保存所有挂起的更改到数据库。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 创建执行策略实例，用于处理可重试的数据库操作。
        /// </summary>
        /// <returns>执行策略实例</returns>
        public IAsyncExecutor CreateExecutor()
        {
            return new DbContextExecutor(_dbContext);
        }

        /// <summary>
        /// 数据库上下文执行器实现。
        /// </summary>
        private class DbContextExecutor : IAsyncExecutor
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
}
