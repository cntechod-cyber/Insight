using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Core.Repositories;

/// <summary>
/// 通用仓储实现，基于 Entity Framework Core 提供数据访问功能。
/// </summary>
/// <typeparam name="TEntity">实体类型</typeparam>
/// <typeparam name="TKey">主键类型</typeparam>
public class Repository<TEntity, TKey> : IRepository<TEntity, TKey> where TEntity : class
{
    /// <summary>
    /// 数据库上下文。
    /// </summary>
    protected readonly DbContext _context;

    /// <summary>
    /// 实体集。
    /// </summary>
    protected readonly DbSet<TEntity> _dbSet;

    /// <summary>
    /// 初始化仓储实例。
    /// </summary>
    /// <param name="context">数据库上下文</param>
    public Repository(DbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _dbSet = context.Set<TEntity>();
    }

    /// <summary>
    /// 根据主键异步获取实体。
    /// </summary>
    /// <param name="id">实体主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>实体对象，如果不存在则返回 null</returns>
    public virtual async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbSet.FindAsync(new object?[] { id }, cancellationToken);
        return entity;
    }

    /// <summary>
    /// 异步获取所有实体。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>实体列表</returns>
    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// 异步获取所有实体作为可枚举对象。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>实体的异步可枚举对象</returns>
    public virtual IAsyncEnumerable<TEntity> GetAllAsyncEnumerable(CancellationToken cancellationToken = default)
    {
        return _dbSet.AsAsyncEnumerable();
    }

    /// <summary>
    /// 异步获取分页数据。
    /// </summary>
    /// <param name="request">分页请求</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>分页结果</returns>
    public virtual async Task<IPaginatedResult<TEntity>> GetPagedAsync(PaginatedRequest request, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<TEntity>(
            items,
            request.PageIndex,
            request.PageSize,
            totalCount);
    }

    /// <summary>
    /// 异步添加实体。
    /// </summary>
    /// <param name="entity">要添加的实体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>添加的实体</returns>
    public virtual async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        var entry = await _dbSet.AddAsync(entity, cancellationToken);
        return entry.Entity;
    }

    /// <summary>
    /// 异步更新实体。
    /// </summary>
    /// <param name="entity">要更新的实体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>更新后的实体</returns>
    public virtual Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        _dbSet.Update(entity);
        return Task.FromResult(entity);
    }

    /// <summary>
    /// 异步删除实体。
    /// </summary>
    /// <param name="entity">要删除的实体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public virtual Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        _dbSet.Remove(entity);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 根据主键异步删除实体。
    /// </summary>
    /// <param name="id">实体主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public virtual async Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        if (entity != null)
        {
            await DeleteAsync(entity, cancellationToken);
        }
    }

    /// <summary>
    /// 异步检查实体是否存在。
    /// </summary>
    /// <param name="id">实体主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>如果存在返回 true，否则返回 false</returns>
    public virtual async Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        return entity != null;
    }

    /// <summary>
    /// 异步获取实体数量。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>实体数量</returns>
    public virtual async Task<long> CountAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.LongCountAsync(cancellationToken);
    }
}


