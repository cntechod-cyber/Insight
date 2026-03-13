using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 重建服务器硬件基线命令处理器。
/// </summary>
public sealed class RebuildServerHardwareBaselineCommandHandler : ICommandHandler<RebuildServerHardwareBaselineCommand, ServerHardwareBaselineDto>
{
    /// <summary>
    /// 服务器硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector _hardwareDetector;

    /// <summary>
    /// 服务器硬件基线存储。
    /// </summary>
    private readonly IServerHardwareBaselineStore _baselineStore;

    /// <summary>
    /// 初始化命令处理器实例。
    /// </summary>
    /// <param name="hardwareDetector">服务器硬件检测器。</param>
    /// <param name="baselineStore">服务器硬件基线存储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    public RebuildServerHardwareBaselineCommandHandler(
        IServerHardwareDetector hardwareDetector,
        IServerHardwareBaselineStore baselineStore,
        IUnitOfWork unitOfWork)
    {
        _hardwareDetector = hardwareDetector ?? throw new ArgumentNullException(nameof(hardwareDetector));
        _baselineStore = baselineStore ?? throw new ArgumentNullException(nameof(baselineStore));
        _ = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <summary>
    /// 处理命令并重建服务器硬件基线。
    /// </summary>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重建后的基线信息。</returns>
    public async Task<IResult<ServerHardwareBaselineDto>> HandleAsync(RebuildServerHardwareBaselineCommand command, CancellationToken cancellationToken = default)
    {
        ServerHardwareSnapshot snapshot = await _hardwareDetector.CaptureHardwareStateAsync(cancellationToken);
        _baselineStore.SaveBaseline(snapshot);
        return Result<ServerHardwareBaselineDto>.Success(new ServerHardwareBaselineDto
        {
            Exists = true,
            Baseline = snapshot
        });
    }
}