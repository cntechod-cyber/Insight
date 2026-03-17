using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取入侵检测策略查询处理器。
/// </summary>
public sealed class GetIntrusionDetectionPolicyQueryHandler : IQueryHandler<GetIntrusionDetectionPolicyQuery, IntrusionDetectionPolicySnapshot>
{
    /// <summary>
    /// 入侵检测策略存储接口。
    /// </summary>
    private readonly IIntrusionDetectionPolicyStore _policyStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="policyStore">入侵检测策略存储接口。</param>
    public GetIntrusionDetectionPolicyQueryHandler(IIntrusionDetectionPolicyStore policyStore)
    {
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
    }

    /// <summary>
    /// 处理查询并返回入侵检测策略快照。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>入侵检测策略快照。</returns>
    public Task<IResult<IntrusionDetectionPolicySnapshot>> HandleAsync(GetIntrusionDetectionPolicyQuery query, CancellationToken cancellationToken = default)
    {
        _ = query;
        _ = cancellationToken;
        IResult<IntrusionDetectionPolicySnapshot> result = Result<IntrusionDetectionPolicySnapshot>.Success(_policyStore.GetCurrent());
        return Task.FromResult(result);
    }
}
