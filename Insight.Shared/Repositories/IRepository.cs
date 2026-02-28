using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;

namespace Insight.Shared.Repositories
{
    /// <summary>
    /// 仓储接口，定义数据访问的标准方法。
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TKey">主键类型</typeparam>
    public interface IRepository<TEntity, in TKey>
        where TEntity : class
    {
        /// <summary>
        /// 根据主键获取实体。
        /// </summary>
        /// <param name="id">主键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>实体，如果不存在则返回 null</returns>
        Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取所有实体。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>实体列表</returns>
        Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步获取所有实体。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>实体异步枚举器</returns>
        IAsyncEnumerable<TEntity> GetAllAsyncEnumerable(CancellationToken cancellationToken = default);

        /// <summary>
        /// 分页查询实体。
        /// </summary>
        /// <param name="request">分页请求</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>分页结果</returns>
        Task<IPaginatedResult<TEntity>> GetPagedAsync(
            PaginatedRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 添加实体。
        /// </summary>
        /// <param name="entity">要添加的实体</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>添加后的实体</returns>
        Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// 更新实体。
        /// </summary>
        /// <param name="entity">要更新的实体</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>更新后的实体</returns>
        Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// 删除实体。
        /// </summary>
        /// <param name="entity">要删除的实体</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// 根据主键删除实体。
        /// </summary>
        /// <param name="id">主键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的任务</returns>
        Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default);

        /// <summary>
        /// 检查实体是否存在。
        /// </summary>
        /// <param name="id">主键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>如果存在返回 true，否则返回 false</returns>
        Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取实体数量。
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>实体数量</returns>
        Task<long> CountAsync(CancellationToken cancellationToken = default);
    }
}
