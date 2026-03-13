using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Models.Integrity;
using Insight.Application.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 获取文件完整性状态查询处理器。
/// </summary>
public sealed class GetFileIntegrityStatusQueryHandler : IQueryHandler<GetFileIntegrityStatusQuery, FileIntegrityStatusDto>
{
    /// <summary>
    /// 文件完整性检查器。
    /// </summary>
    private readonly IFileIntegrityChecker _fileIntegrityChecker;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore _settingsStore;

    /// <summary>
    /// 初始化查询处理器实例。
    /// </summary>
    /// <param name="fileIntegrityChecker">文件完整性检查器。</param>
    /// <param name="settingsStore">硬件保护设置存储接口。</param>
    public GetFileIntegrityStatusQueryHandler(IFileIntegrityChecker fileIntegrityChecker, IHardwareProtectionSettingsStore settingsStore)
    {
        _fileIntegrityChecker = fileIntegrityChecker ?? throw new ArgumentNullException(nameof(fileIntegrityChecker));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
    }

    /// <summary>
    /// 处理查询并执行一次文件完整性校验。
    /// </summary>
    /// <param name="query">查询对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>文件完整性状态。</returns>
    public async Task<IResult<FileIntegrityStatusDto>> HandleAsync(GetFileIntegrityStatusQuery query, CancellationToken cancellationToken = default)
    {
        HardwareProtectionSettingsSnapshot settings = _settingsStore.GetCurrent();
        FileIntegrityCheckResult result = await _fileIntegrityChecker.CheckAsync(cancellationToken);
        FileIntegrityStatusDto dto = new()
        {
            Enabled = settings.FileIntegrityEnabled,
            IsValid = result.IsValid,
            CheckedAtUtc = DateTime.UtcNow,
            Issues = result.Issues
        };
        return Result<FileIntegrityStatusDto>.Success(dto);
    }
}