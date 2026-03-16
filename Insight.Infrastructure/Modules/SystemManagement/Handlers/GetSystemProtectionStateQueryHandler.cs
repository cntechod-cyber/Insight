using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Messaging.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 系统保护状态查询处理器。
/// </summary>
public sealed class GetSystemProtectionStateQueryHandler : IQueryHandler<GetSystemProtectionStateQuery, SystemProtectionStateSnapshot>
{
    /// <summary>
    /// 系统保护状态存储接口。
    /// </summary>
    private readonly ISystemProtectionStateStore _stateStore;

    /// <summary>
    /// 初始化系统保护状态查询处理器实例。
    /// </summary>
    /// <param name="stateStore">系统保护状态存储接口。</param>
    public GetSystemProtectionStateQueryHandler(ISystemProtectionStateStore stateStore)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
    }

    /// <summary>
    /// 处理系统保护状态查询。
    /// </summary>
    /// <param name="query">系统保护状态查询。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统保护状态快照。</returns>
    public Task<IResult<SystemProtectionStateSnapshot>> HandleAsync(GetSystemProtectionStateQuery query, CancellationToken cancellationToken = default)
    {
        SystemProtectionStateSnapshot snapshot = _stateStore.GetCurrent();
        return Task.FromResult<IResult<SystemProtectionStateSnapshot>>(Result<SystemProtectionStateSnapshot>.Success(snapshot));
    }
}



