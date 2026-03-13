using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 获取硬件保护设置查询处理器。
/// </summary>
public sealed class GetHardwareProtectionSettingsQueryHandler : IQueryHandler<GetHardwareProtectionSettingsQuery, HardwareProtectionSettingsSnapshot>
{
    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore _settingsStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="settingsStore">硬件保护设置存储接口。</param>
    public GetHardwareProtectionSettingsQueryHandler(IHardwareProtectionSettingsStore settingsStore)
    {
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
    }

    /// <summary>
    /// 处理查询并返回当前硬件保护设置。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>硬件保护设置快照。</returns>
    public Task<IResult<HardwareProtectionSettingsSnapshot>> HandleAsync(GetHardwareProtectionSettingsQuery query, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IResult<HardwareProtectionSettingsSnapshot>>(Result<HardwareProtectionSettingsSnapshot>.Success(_settingsStore.GetCurrent()));
    }
}