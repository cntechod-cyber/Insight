using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Validation;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors;

/// <summary>
/// 硬件保护行为，检测服务器硬件和系统完整性。
/// 防止服务器硬件被破坏、系统被降级或被入侵。
/// </summary>
/// <typeparam name="TRequest">请求类型</typeparam>
/// <typeparam name="TResponse">响应类型</typeparam>
public class HardwareGuardBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出硬件保护行为日志。
    /// </summary>
    private readonly ILogger<HardwareGuardBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 服务器硬件检测提供者，用于采集和验证服务器硬件状态。
    /// </summary>
    private readonly IServerHardwareDetector? _hardwareDetector;

    /// <summary>
    /// 初始化硬件保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="hardwareDetector">服务器硬件检测提供者（可选）</param>
    public HardwareGuardBehavior(
        ILogger<HardwareGuardBehavior<TRequest, TResponse>> logger,
        IServerHardwareDetector? hardwareDetector = null)
    {
        _logger = logger;
        _hardwareDetector = hardwareDetector;
    }

    /// <summary>
    /// 异步处理请求，执行服务器硬件状态检查。
    /// </summary>
    /// <param name="request">请求对象</param>
    /// <param name="next">下一个处理程序的委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的响应结果</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("HardwareGuardBehavior running for {RequestType}", typeof(TRequest).Name);

        // 如果是需要硬件验证的请求，检查服务器硬件状态
        if (request is IHardwareGuardedRequest hardwareGuardedRequest && hardwareGuardedRequest.RequireHardwareValidation)
        {
            // 验证服务器硬件指纹格式（向后兼容）
            string fingerprint = hardwareGuardedRequest.HardwareFingerprint?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(fingerprint))
            {
                throw new Exceptions.ApplicationException("硬件指纹不能为空。", "HARDWARE_FINGERPRINT_REQUIRED");
            }

            if (!InputFormatValidator.IsValidHardwareFingerprint(fingerprint))
            {
                throw new Exceptions.ApplicationException("硬件指纹格式无效。", "HARDWARE_FINGERPRINT_INVALID");
            }

            _logger.LogDebug("硬件指纹验证通过: {Fingerprint}", fingerprint);

            // 如果配置了硬件检测器，检查服务器硬件状态
            if (_hardwareDetector != null)
            {
                await ValidateServerHardwareHealthAsync(fingerprint, cancellationToken);
            }
        }

        return await next();
    }

    /// <summary>
    /// 验证服务器硬件健康状态。
    /// </summary>
    private async Task ValidateServerHardwareHealthAsync(string expectedServerFingerprint, CancellationToken cancellationToken)
    {
        try
        {
            var currentHardware = await _hardwareDetector!.CaptureHardwareStateAsync();
            var verifyResult = _hardwareDetector.VerifyHardwareIntegrity(currentHardware);

            // 检查当前服务器硬件指纹是否与许可证绑定的指纹一致
            if (currentHardware.Fingerprint != expectedServerFingerprint)
            {
                _logger.LogError(
                    "服务器硬件指纹不匹配！许可证绑定的指纹: {Expected}, 当前指纹: {Current}。" +
                    "许可证可能被转移到了不同的服务器。",
                    expectedServerFingerprint,
                    currentHardware.Fingerprint);

                throw new Exceptions.ApplicationException(
                    "许可证与当前服务器硬件不匹配。许可证已绑定到不同的服务器。",
                    "SERVER_HARDWARE_MISMATCH");
            }

            // 检查服务器硬件是否被破坏或入侵
            if (verifyResult.Status == HardwareStatusEnum.Compromised)
            {
                _logger.LogWarning(
                    "服务器硬件状态异常！{Reason} 变化部件: {Components}",
                    verifyResult.AnomalyReason,
                    string.Join(", ", verifyResult.ChangedComponents));

                throw new Exceptions.ApplicationException(
                    "服务器硬件状态异常，可能被破坏或入侵。" +
                    $"异常: {verifyResult.AnomalyReason}",
                    "SERVER_HARDWARE_COMPROMISED");
            }

            if (verifyResult.Status == HardwareStatusEnum.Critical)
            {
                _logger.LogError(
                    "服务器硬件处于危险状态！{Reason}",
                    verifyResult.AnomalyReason);

                throw new Exceptions.ApplicationException(
                    "服务器硬件处于严重受损或被入侵状态，无法继续服务。",
                    "SERVER_HARDWARE_CRITICAL");
            }

            _logger.LogInformation("服务器硬件状态正常，指纹: {Fingerprint}", currentHardware.Fingerprint);
        }
        catch (Exceptions.ApplicationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "验证服务器硬件状态时发生错误");
            // 硬件检测失败时，为了安全起见，也应该拒绝请求
            throw new Exceptions.ApplicationException(
                "无法验证服务器硬件状态。请稍后重试。",
                "SERVER_HARDWARE_VERIFICATION_FAILED");
        }
    }
}

