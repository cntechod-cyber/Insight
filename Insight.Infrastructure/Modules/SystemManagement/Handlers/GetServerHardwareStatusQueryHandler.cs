using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Messaging.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 获取服务器硬件状态查询处理器。
/// </summary>
public class GetServerHardwareStatusQueryHandler : IQueryHandler<GetServerHardwareStatusQuery, ServerHardwareStatusDto>
{
    /// <summary>
    /// 服务器硬件检测器。
    /// </summary>
    private readonly IServerHardwareDetector _hardwareDetector;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<GetServerHardwareStatusQueryHandler> _logger;

    /// <summary>
    /// 初始化处理器。
    /// </summary>
    /// <param name="hardwareDetector">服务器硬件检测器</param>
    /// <param name="logger">日志记录器</param>
    public GetServerHardwareStatusQueryHandler(
        IServerHardwareDetector hardwareDetector,
        ILogger<GetServerHardwareStatusQueryHandler> logger)
    {
        _hardwareDetector = hardwareDetector ?? throw new ArgumentNullException(nameof(hardwareDetector));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 处理查询，返回服务器硬件状态。
    /// </summary>
    public async Task<IResult<ServerHardwareStatusDto>> HandleAsync(
        GetServerHardwareStatusQuery query,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("开始采集服务器硬件状态.");

            // 采集硬件状态
            var hardwareSnapshot = await _hardwareDetector.CaptureHardwareStateAsync();

            // 由于这是首次查询，基线就是当前状态
            var verifyResult = _hardwareDetector.VerifyHardwareIntegrity(hardwareSnapshot);

            var dto = new ServerHardwareStatusDto
            {
                Status = verifyResult.Status.ToString(),
                HardwareFingerprint = hardwareSnapshot.Fingerprint ?? string.Empty,
                CpuInfo = hardwareSnapshot.CpuInfo ?? string.Empty,
                MotherboardSerial = hardwareSnapshot.MotherboardSerial ?? string.Empty,
                StorageDeviceSerial = hardwareSnapshot.StorageDeviceSerial ?? string.Empty,
                NicMacAddress = hardwareSnapshot.NicMacAddress ?? string.Empty,
                OsVersionInfo = hardwareSnapshot.OsVersionInfo ?? string.Empty,
                SystemUuid = hardwareSnapshot.SystemUuid ?? string.Empty,
                FirmwareVersion = hardwareSnapshot.FirmwareVersion ?? string.Empty,
                CapturedAt = hardwareSnapshot.CapturedAt,
                RiskLevel = verifyResult.RiskLevel.ToString(),
                IsHealthy = verifyResult.Status == HardwareStatusEnum.Intact
            };

            _logger.LogInformation(
                "服务器硬件状态查询完成。指纹: {Fingerprint}, 状态: {Status}, 风险等级: {RiskLevel}",
                dto.HardwareFingerprint,
                dto.Status,
                dto.RiskLevel);

            return await Task.FromResult(Result<ServerHardwareStatusDto>.Success(dto));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询服务器硬件状态时发生错误");
            return await Task.FromResult(
                Result<ServerHardwareStatusDto>.Fail(
                    "无法查询服务器硬件状态。请稍后重试。",
                    "SERVER_HARDWARE_QUERY_FAILED"));
        }
    }
}



