using Insight.Shared.Repositories;

namespace Insight.Shared.UnitOfWork
{
    /// <summary>
    /// 工作单元接口，定义事务管理的标准方法。
    /// </summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// 异步提交所有更改。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task CommitAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步回滚所有更改。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task RollbackAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取指定类型的仓储。
        /// </summary>
        /// <typeparam name="TEntity">实体类型</typeparam>
        /// <typeparam name="TKey">主键类型</typeparam>
        /// <returns>仓储实例</returns>
        IRepository<TEntity, TKey> GetRepository<TEntity, TKey>()
            where TEntity : class;
    }
}
