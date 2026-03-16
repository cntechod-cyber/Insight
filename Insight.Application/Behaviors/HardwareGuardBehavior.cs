using Insight.Application.Interfaces;
using Insight.Application.Commands;
using Insight.Application.Models;
using Insight.Application.Models.Integrity;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Queries;
using Insight.Application.Validation;
using Insight.Models.Enums;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors;

/// <summary>
/// 硬件保护行为，检测服务器硬件和系统完整性。
/// 防止服务器硬件被破坏、系统被降级或被入侵。
/// 注：硬件指纹的绑定和验证由各个命令处理器负责，本行为只负责硬件状态检查。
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
    /// 系统保护状态存储接口，用于读取与更新保护模式。
    /// </summary>
    private readonly ISystemProtectionStateStore? _systemProtectionStateStore;

    /// <summary>
    /// 文件完整性检查器。
    /// </summary>
    private readonly IFileIntegrityChecker? _fileIntegrityChecker;

    /// <summary>
    /// 硬件保护设置存储接口。
    /// </summary>
    private readonly IHardwareProtectionSettingsStore? _hardwareProtectionSettingsStore;

    /// <summary>
    /// 初始化硬件保护行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="hardwareDetector">服务器硬件检测提供者（可选）</param>
    /// <param name="systemProtectionStateStore">系统保护状态存储接口（可选）</param>
    public HardwareGuardBehavior(
        ILogger<HardwareGuardBehavior<TRequest, TResponse>> logger,
        IServerHardwareDetector? hardwareDetector = null,
        ISystemProtectionStateStore? systemProtectionStateStore = null,
        IFileIntegrityChecker? fileIntegrityChecker = null,
        IHardwareProtectionSettingsStore? hardwareProtectionSettingsStore = null)
    {
        _logger = logger;
        _hardwareDetector = hardwareDetector;
        _systemProtectionStateStore = systemProtectionStateStore;
        _fileIntegrityChecker = fileIntegrityChecker;
        _hardwareProtectionSettingsStore = hardwareProtectionSettingsStore;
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
        HardwareProtectionSettingsSnapshot settings = GetCurrentSettings();
        if (!settings.HardwareGuardEnabled)
        {
            return await next();
        }

        _logger.LogDebug("HardwareGuardBehavior running for {RequestType}", typeof(TRequest).Name);
        EnsureRequestAllowedByProtectionMode(request);

        // 如果是需要硬件验证的请求，检查服务器硬件状态
        if (request is IHardwareGuardedRequest hardwareGuardedRequest && hardwareGuardedRequest.RequireHardwareValidation)
        {
            if (settings.RuntimeFileIntegrityCheckEnabled)
            {
                await ValidateRuntimeFileIntegrityAsync(settings, cancellationToken);
            }

            // 如果配置了硬件检测器，检查服务器硬件状态
            if (settings.HardwareValidationEnabled && _hardwareDetector != null)
            {
                await ValidateServerHardwareHealthAsync(cancellationToken);
            }
        }

        return await next();
    }

    /// <summary>
    /// 验证服务器硬件健康状态。
    /// 检查硬件是否被破坏、系统是否被降级或被入侵。
    /// </summary>
    private async Task ValidateServerHardwareHealthAsync(CancellationToken cancellationToken)
    {
        try
        {
            var currentHardware = await _hardwareDetector!.CaptureHardwareStateAsync(cancellationToken);
            var verifyResult = _hardwareDetector.VerifyHardwareIntegrity(currentHardware);

            // 检查服务器硬件是否被破坏或入侵
            if (verifyResult.Status == HardwareStatusEnum.Compromised)
            {
                _systemProtectionStateStore?.SetMode(
                    SystemProtectionMode.ReadOnlyDegraded,
                    verifyResult.AnomalyReason ?? "hardware compromised",
                    DateTime.UtcNow,
                    "hardware-guard");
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
                _systemProtectionStateStore?.SetMode(
                    SystemProtectionMode.EmergencyLocked,
                    verifyResult.AnomalyReason ?? "hardware critical",
                    DateTime.UtcNow,
                    "hardware-guard");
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
            _systemProtectionStateStore?.SetMode(
                SystemProtectionMode.ReadOnlyDegraded,
                "hardware verification failed",
                DateTime.UtcNow,
                "hardware-guard");
            _logger.LogError(ex, "验证服务器硬件状态时发生错误");
            // 硬件检测失败时，为了安全起见，也应该拒绝请求
            throw new Exceptions.ApplicationException(
                "无法验证服务器硬件状态。请稍后重试。",
                "SERVER_HARDWARE_VERIFICATION_FAILED");
        }
    }

    /// <summary>
    /// 验证运行期文件完整性状态。
    /// </summary>
    /// <param name="settings">硬件保护设置。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>异步任务。</returns>
    private async Task ValidateRuntimeFileIntegrityAsync(HardwareProtectionSettingsSnapshot settings, CancellationToken cancellationToken)
    {
        if (_fileIntegrityChecker == null)
        {
            await HandleIntegrityFailureAsync(settings, "file integrity checker unavailable", [], "SERVER_FILE_INTEGRITY_CHECKER_UNAVAILABLE");
            return;
        }

        try
        {
            FileIntegrityCheckResult result = await _fileIntegrityChecker.CheckAsync(cancellationToken);
            if (result.IsValid)
            {
                return;
            }

            await HandleIntegrityFailureAsync(
                settings,
                BuildIntegrityReason(result.Issues),
                result.Issues.Select(issue => issue.FilePath).ToList(),
                result.Issues.Count >= 3 ? "SERVER_FILE_INTEGRITY_CRITICAL" : "SERVER_FILE_INTEGRITY_INVALID");
        }
        catch (Exceptions.ApplicationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (!settings.FailClosedOnCheckError)
            {
                _logger.LogWarning(ex, "运行期文件完整性校验失败，但当前配置允许继续请求。");
                return;
            }

            _systemProtectionStateStore?.SetMode(
                SystemProtectionMode.ReadOnlyDegraded,
                "file integrity verification failed",
                DateTime.UtcNow,
                "file-integrity");
            _logger.LogError(ex, "运行期文件完整性校验失败");
            throw new Exceptions.ApplicationException(
                "无法完成运行期文件完整性校验。",
                "SERVER_FILE_INTEGRITY_VERIFICATION_FAILED");
        }
    }

    /// <summary>
    /// 处理文件完整性失败场景。
    /// </summary>
    /// <param name="settings">硬件保护设置。</param>
    /// <param name="reason">异常原因。</param>
    /// <param name="issueFiles">异常文件列表。</param>
    /// <param name="errorCode">错误代码。</param>
    /// <returns>异步任务。</returns>
    private Task HandleIntegrityFailureAsync(HardwareProtectionSettingsSnapshot settings, string reason, IReadOnlyCollection<string> issueFiles, string errorCode)
    {
        if (!settings.FailClosedOnCheckError)
        {
            _logger.LogWarning("运行期文件完整性校验未通过，但当前配置允许继续请求。原因: {Reason}", reason);
            return Task.CompletedTask;
        }

        SystemProtectionMode targetMode = issueFiles.Count >= 3 ? SystemProtectionMode.EmergencyLocked : SystemProtectionMode.ReadOnlyDegraded;
        _systemProtectionStateStore?.SetMode(targetMode, reason, DateTime.UtcNow, "file-integrity");
        _logger.LogError("运行期文件完整性校验未通过。原因: {Reason}, 文件: {Files}", reason, string.Join(", ", issueFiles));
        throw new Exceptions.ApplicationException(
            targetMode == SystemProtectionMode.EmergencyLocked ? "运行期文件完整性严重异常，系统已锁定。" : "运行期文件完整性异常，当前请求已拒绝。",
            errorCode);
    }

    /// <summary>
    /// 构建文件完整性异常原因描述。
    /// </summary>
    /// <param name="issues">完整性问题列表。</param>
    /// <returns>异常原因描述。</returns>
    private static string BuildIntegrityReason(IReadOnlyCollection<FileIntegrityIssue> issues)
    {
        if (issues.Count == 0)
        {
            return "file integrity validation failed";
        }

        string detail = string.Join("; ", issues.Take(3).Select(issue => $"{issue.FilePath}:{issue.Reason}"));
        return $"file integrity violation detected: {detail}";
    }

    /// <summary>
    /// 获取当前硬件保护设置。
    /// </summary>
    /// <returns>硬件保护设置快照。</returns>
    private HardwareProtectionSettingsSnapshot GetCurrentSettings()
    {
        return _hardwareProtectionSettingsStore?.GetCurrent() ?? new HardwareProtectionSettingsSnapshot();
    }

    private void EnsureRequestAllowedByProtectionMode(TRequest request)
    {
        if (_systemProtectionStateStore == null)
        {
            return;
        }

        SystemProtectionStateSnapshot current = _systemProtectionStateStore.GetCurrent();
        if (current.Mode == SystemProtectionMode.Normal)
        {
            return;
        }

        if (IsProtectionRemediationRequest(request))
        {
            return;
        }

        if (current.Mode == SystemProtectionMode.EmergencyLocked)
        {
            throw new Exceptions.ApplicationException(
                $"系统处于紧急锁定状态，当前请求已拒绝。原因：{current.Reason}",
                "SYSTEM_EMERGENCY_LOCKED");
        }

        if (current.Mode == SystemProtectionMode.ReadOnlyDegraded && request is BaseCommand)
        {
            throw new Exceptions.ApplicationException(
                $"系统处于只读降级状态，写操作已禁用。原因：{current.Reason}",
                "SYSTEM_READ_ONLY_DEGRADED");
        }

        if (current.Mode == SystemProtectionMode.Recovery && request is BaseCommand)
        {
            throw new Exceptions.ApplicationException(
                $"系统处于恢复模式，仅允许恢复相关操作。原因：{current.Reason}",
                "SYSTEM_RECOVERY_MODE");
        }

        if (current.Mode == SystemProtectionMode.Rollback && request is BaseCommand)
        {
            throw new Exceptions.ApplicationException(
                $"系统处于回滚状态，写操作已禁用。原因：{current.Reason}",
                "SYSTEM_ROLLBACK_MODE");
        }
    }

    /// <summary>
    /// 判断请求是否属于保护修复与运维诊断请求。
    /// </summary>
    /// <param name="request">请求对象。</param>
    /// <returns>是否属于保护修复与运维诊断请求。</returns>
    private static bool IsProtectionRemediationRequest(TRequest request)
    {
        return request is GetSystemProtectionStateQuery
            or GetSystemProtectionHistoryQuery
            or GetSystemStatusQuery
            or GetServerHardwareStatusQuery
            or GetServerHardwareBaselineQuery
            or GetHardwareProtectionSettingsQuery
            or GetFileIntegrityStatusQuery
            or LoginUserCommand
            or RequestLoginChallengeCommand
            or SsoLoginCommand
            or SetSystemProtectionModeCommand
            or RecoverSystemCommand
            or RebuildServerHardwareBaselineCommand
            or UpdateHardwareProtectionSettingsCommand;
    }
}

