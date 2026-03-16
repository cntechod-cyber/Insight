using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace Insight.Infrastructure.Modules.SystemManagement.Services;

/// <summary>
/// 基于数据库的系统保护状态存储实现。
/// </summary>
public sealed class DbSystemProtectionStateStore : ISystemProtectionStateStore
{
    /// <summary>
    /// 默认状态记录名称。
    /// </summary>
    private const string CurrentStateName = "Current";

    /// <summary>
    /// 服务作用域工厂。
    /// </summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 初始化数据库系统保护状态存储实例。
    /// </summary>
    /// <param name="scopeFactory">服务作用域工厂。</param>
    public DbSystemProtectionStateStore(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    /// <summary>
    /// 获取当前系统保护状态快照。
    /// </summary>
    /// <returns>当前保护状态快照。</returns>
    public SystemProtectionStateSnapshot GetCurrent()
    {
        lock (_syncRoot)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            SystemProtectionState entity = EnsureCurrentEntity(dbContext);
            return new SystemProtectionStateSnapshot(entity.Mode, entity.Reason, entity.UpdatedAtUtc);
        }
    }

    /// <summary>
    /// 设置系统保护模式并记录原因与时间。
    /// </summary>
    /// <param name="mode">目标保护模式。</param>
    /// <param name="reason">切换原因。</param>
    /// <param name="updatedAtUtc">切换时间（UTC）。</param>
    public void SetMode(SystemProtectionMode mode, string reason, DateTime updatedAtUtc, string? changedBy = null)
    {
        string normalizedReason = string.IsNullOrWhiteSpace(reason) ? "manual operation" : reason.Trim();
        string normalizedChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "system" : changedBy.Trim();
        lock (_syncRoot)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            SystemProtectionState entity = EnsureCurrentEntity(dbContext);
            entity.Mode = mode;
            entity.Reason = normalizedReason;
            entity.UpdatedAtUtc = updatedAtUtc;
            entity.UpdatedAt = updatedAtUtc;
            entity.UpdatedBy = normalizedChangedBy;
            dbContext.SystemProtectionStateHistories.Add(new SystemProtectionStateHistory
            {
                Mode = mode,
                Reason = normalizedReason,
                ChangedBy = normalizedChangedBy,
                ChangedAtUtc = updatedAtUtc,
                CreatedAt = updatedAtUtc,
                CreatedBy = normalizedChangedBy
            });
            dbContext.SaveChanges();
        }
    }

    /// <summary>
    /// 确保当前状态记录存在。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <returns>当前状态实体。</returns>
    private static SystemProtectionState EnsureCurrentEntity(AppDbContext dbContext)
    {
        SystemProtectionState? entity = dbContext.SystemProtectionStates
            .FirstOrDefault(item => item.Name == CurrentStateName);
        if (entity != null)
        {
            return entity;
        }

        entity = new SystemProtectionState
        {
            Name = CurrentStateName,
            Mode = SystemProtectionMode.Normal,
            Reason = "system initialized",
            UpdatedAtUtc = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "system"
        };
        dbContext.SystemProtectionStates.Add(entity);
        dbContext.SaveChanges();
        return entity;
    }
}


