using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Infrastructure.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 获取服务器硬件基线查询处理器。
/// </summary>
public sealed class GetServerHardwareBaselineQueryHandler : IQueryHandler<GetServerHardwareBaselineQuery, ServerHardwareBaselineDto>
{
    /// <summary>
    /// 服务器硬件基线存储。
    /// </summary>
    private readonly IServerHardwareBaselineStore _baselineStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="baselineStore">服务器硬件基线存储。</param>
    public GetServerHardwareBaselineQueryHandler(IServerHardwareBaselineStore baselineStore)
    {
        _baselineStore = baselineStore ?? throw new ArgumentNullException(nameof(baselineStore));
    }

    /// <summary>
    /// 处理查询并返回服务器硬件基线。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>服务器硬件基线信息。</returns>
    public Task<IResult<ServerHardwareBaselineDto>> HandleAsync(GetServerHardwareBaselineQuery query, CancellationToken cancellationToken = default)
    {
        ServerHardwareSnapshot? baseline = _baselineStore.LoadBaseline();
        ServerHardwareBaselineDto dto = new()
        {
            Exists = baseline != null,
            Baseline = baseline
        };
        return Task.FromResult<IResult<ServerHardwareBaselineDto>>(Result<ServerHardwareBaselineDto>.Success(dto));
    }
}