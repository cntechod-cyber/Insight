using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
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
        RuntimeProtectionOverview overview = new(
            _systemProtectionStateStore.GetCurrent(),
            _moduleProtectionStateStore.GetAll().OrderBy(item => item.ModuleName, StringComparer.OrdinalIgnoreCase).ToArray(),
            _runtimeComponentHealthRegistry.GetSnapshots().OrderBy(item => item.ComponentName, StringComparer.OrdinalIgnoreCase).ToArray(),
            _runtimeProtectionEventStore.GetRecent(query.EventLimit),
            _timeProvider.UtcNow);
        IResult<RuntimeProtectionOverview> result = Result<RuntimeProtectionOverview>.Success(overview);
        return Task.FromResult(result);
    }
}
