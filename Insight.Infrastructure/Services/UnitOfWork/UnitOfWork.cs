using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork;

/// <summary>
/// 工作单元实现，管理数据库上下文和事务。
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    /// <summary>
    /// 数据库上下文。
    /// </summary>
    private readonly DbContext _context;

    /// <summary>
    /// 仓储字典，缓存已创建的仓储实例。
    /// </summary>
    private readonly Dictionary<Type, object> _repositories = new();

    /// <summary>
    /// 初始化工作单元实例。
    /// </summary>
    /// <param name="context">数据库上下文</param>
    public UnitOfWork(DbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// 异步提交所有更改到数据库。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// 异步回滚所有未提交的更改。
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的任务</returns>
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in _context.ChangeTracker.Entries())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.State = EntityState.Detached;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    await entry.ReloadAsync(cancellationToken);
                    break;
            }
        }
    }

    /// <summary>
    /// 获取指定实体类型的工作单元。
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TKey">主键类型</typeparam>
    /// <returns>实体的工作单元</returns>
    public IRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : class
    {
        var entityType = typeof(TEntity);

        if (!_repositories.ContainsKey(entityType))
        {
            var repositoryType = typeof(Insight.Infrastructure.Core.Repositories.Repository<,>).MakeGenericType(entityType, typeof(TKey));
            var repository = Activator.CreateInstance(repositoryType, _context)
                ?? throw new InvalidOperationException($"无法创建仓储类型 {repositoryType.Name}");

            _repositories[entityType] = repository;
        }

        return (IRepository<TEntity, TKey>)_repositories[entityType];
    }
}


