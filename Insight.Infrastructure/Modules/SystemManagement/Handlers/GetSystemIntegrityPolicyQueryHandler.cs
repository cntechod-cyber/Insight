using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取系统完整性策略查询处理器。
/// </summary>
public sealed class GetSystemIntegrityPolicyQueryHandler : IQueryHandler<GetSystemIntegrityPolicyQuery, SystemIntegrityPolicySnapshot>
{
    /// <summary>
    /// 系统完整性策略存储接口。
    /// </summary>
    private readonly ISystemIntegrityPolicyStore _policyStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="policyStore">系统完整性策略存储接口。</param>
    public GetSystemIntegrityPolicyQueryHandler(ISystemIntegrityPolicyStore policyStore)
    {
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
    }

    /// <summary>
    /// 处理查询并返回系统完整性策略快照。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>系统完整性策略快照。</returns>
    public Task<IResult<SystemIntegrityPolicySnapshot>> HandleAsync(GetSystemIntegrityPolicyQuery query, CancellationToken cancellationToken = default)
    {
        _ = query;
        _ = cancellationToken;
        IResult<SystemIntegrityPolicySnapshot> result = Result<SystemIntegrityPolicySnapshot>.Success(_policyStore.GetCurrent());
        return Task.FromResult(result);
    }
}
