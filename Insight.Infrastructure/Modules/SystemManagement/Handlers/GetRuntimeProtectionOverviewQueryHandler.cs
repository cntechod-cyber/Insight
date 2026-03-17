using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 运行时保护总览查询处理器。
/// </summary>
public sealed class GetRuntimeProtectionOverviewQueryHandler : IQueryHandler<GetRuntimeProtectionOverviewQuery, RuntimeProtectionOverview>
{
    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry _runtimeComponentHealthRegistry;

    /// <summary>
    /// 模块保护状态存储接口。
    /// </summary>
    private readonly IModuleProtectionStateStore _moduleProtectionStateStore;

    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _systemProtectionStateStore;

    /// <summary>
    /// 运行时保护事件存储接口。
    /// </summary>
    private readonly IRuntimeProtectionEventStore _runtimeProtectionEventStore;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化运行时保护总览查询处理器实例。
    /// </summary>
    /// <param name="runtimeComponentHealthRegistry">运行时组件健康注册表。</param>
    /// <param name="moduleProtectionStateStore">模块保护状态存储接口。</param>
    /// <param name="systemProtectionStateStore">系统保护状态存储接口。</param>
    /// <param name="runtimeProtectionEventStore">运行时保护事件存储接口。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public GetRuntimeProtectionOverviewQueryHandler(IRuntimeComponentHealthRegistry runtimeComponentHealthRegistry, IModuleProtectionStateStore moduleProtectionStateStore, ISystemProtectionStateStore systemProtectionStateStore, IRuntimeProtectionEventStore runtimeProtectionEventStore, ITimeProvider? timeProvider = null)
    {
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry ?? throw new ArgumentNullException(nameof(runtimeComponentHealthRegistry));
        _moduleProtectionStateStore = moduleProtectionStateStore ?? throw new ArgumentNullException(nameof(moduleProtectionStateStore));
        _systemProtectionStateStore = systemProtectionStateStore ?? throw new ArgumentNullException(nameof(systemProtectionStateStore));
        _runtimeProtectionEventStore = runtimeProtectionEventStore ?? throw new ArgumentNullException(nameof(runtimeProtectionEventStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理运行时保护总览查询。
    /// </summary>
    /// <param name="query">查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>运行时保护总览结果。</returns>
    public Task<IResult<RuntimeProtectionOverview>> HandleAsync(GetRuntimeProtectionOverviewQuery query, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        IReadOnlyCollection<ModuleProtectionStateSnapshot> moduleProtections = _moduleProtectionStateStore
            .GetAll()
            .OrderBy(item => item.ModuleName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        IEnumerable<RuntimeComponentHealthSnapshot> filteredComponents = _runtimeComponentHealthRegistry
            .GetSnapshots()
            .Where(item => query.ComponentState == null || item.State == query.ComponentState.Value)
            .Where(item => query.ComponentType == null || item.ComponentType == query.ComponentType.Value)
            .Where(item => string.IsNullOrWhiteSpace(query.ComponentName) || item.ComponentName.Contains(query.ComponentName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.ComponentName, StringComparer.OrdinalIgnoreCase);

        IEnumerable<RuntimeProtectionEventEntry> filteredEvents = _runtimeProtectionEventStore
            .GetAll()
            .Where(item => query.EventKind == null || item.Kind == query.EventKind.Value)
            .Where(item => string.IsNullOrWhiteSpace(query.EventComponentName) || item.ComponentName.Contains(query.EventComponentName, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(query.EventModuleName) || (!string.IsNullOrWhiteSpace(item.ModuleName) && item.ModuleName.Contains(query.EventModuleName, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(item => item.OccurredAtUtc);

        RuntimeProtectionOverview overview = new(
            _systemProtectionStateStore.GetCurrent(),
            moduleProtections,
            Paginate(filteredComponents, query.ComponentPage, query.ComponentPageSize),
            Paginate(filteredEvents, query.EventPage, query.EventPageSize),
            _timeProvider.UtcNow);
        IResult<RuntimeProtectionOverview> result = Result<RuntimeProtectionOverview>.Success(overview);
        return Task.FromResult(result);
    }

    /// <summary>
    /// 对枚举结果执行分页。
    /// </summary>
    /// <typeparam name="T">数据项类型。</typeparam>
    /// <param name="source">源数据。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">分页大小。</param>
    /// <returns>分页结果。</returns>
    private static IPaginatedResult<T> Paginate<T>(IEnumerable<T> source, int page, int pageSize)
    {
        int normalizedPageSize = pageSize > 0 ? pageSize : 10;
        int normalizedPage = page > 0 ? page : 1;
        T[] allItems = source.ToArray();
        int pageIndex = normalizedPage - 1;
        IReadOnlyList<T> items = allItems
            .Skip(pageIndex * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToArray();
        return new PaginatedResult<T>(items, pageIndex, normalizedPageSize, allItems.Length);
    }
}
