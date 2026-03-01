using System.Threading;
using System.Threading.Tasks;

namespace Insight.Shared.UnitOfWork
{
    /// <summary>
    /// 事务管理器接口，抽象数据库事务操作。
    /// </summary>
    public interface ITransactionManager
    {
        /// <summary>
        /// 异步开始事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步提交事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task CommitTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步回滚事务。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步保存所有挂起的更改。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task SaveChangesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 创建执行策略，用于处理可重试的数据库操作。
        /// </summary>
        /// <returns>执行策略实例</returns>
        IAsyncExecutor CreateExecutor();
    }
}
