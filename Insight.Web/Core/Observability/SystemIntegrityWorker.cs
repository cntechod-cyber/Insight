using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Core.Enums;
using Insight.Infrastructure.Core.Data;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Observability;

/// <summary>
/// 系统完整性检测后台服务。
/// </summary>
public sealed class SystemIntegrityWorker : BackgroundService
{

    /// <summary>
    /// 审计日志签名算法名称。
    /// </summary>
    private const string AuditSignatureAlgorithm = "SHA256";

    /// <summary>
    /// 系统完整性配置选项。
    /// </summary>
    private readonly SystemIntegrityOptions _options;

    /// <summary>
    /// 应用配置对象。
    /// </summary>
    private readonly IConfiguration _configuration;

    /// <summary>
    /// 作用域工厂。
    /// </summary>
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<SystemIntegrityWorker> _logger;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 系统安全检测事件存储接口。
    /// </summary>
    private readonly ISystemSecurityDetectionStore _detectionStore;

    /// <summary>
    /// 系统完整性策略存储接口。
    /// </summary>
    private readonly ISystemIntegrityPolicyStore _policyStore;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 内容根目录。
    /// </summary>
    private readonly string _contentRootPath;

    /// <summary>
    /// 配置基线哈希。
    /// </summary>
    private readonly Dictionary<string, string> _configurationFingerprints = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 文件基线哈希。
    /// </summary>
    private readonly Dictionary<string, string> _fileFingerprints = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 数据表基线哈希。
    /// </summary>
    private readonly Dictionary<string, string> _tableFingerprints = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 上次告警触发时间记录。
    /// </summary>
    private readonly Dictionary<string, DateTime> _lastAlertUtcById = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 是否已经建立基线。
    /// </summary>
    private bool _baselineInitialized;

    /// <summary>
    /// 内部状态同步锁。
    /// </summary>
    private readonly object _stateSyncRoot = new();

    /// <summary>
    /// 运行时组件健康注册表。
    /// </summary>
    private readonly IRuntimeComponentHealthRegistry? _runtimeComponentHealthRegistry;

    /// <summary>
    /// 已完成评估次数。
    /// </summary>
    private long _completedEvaluations;

    /// <summary>
    /// 初始化系统完整性检测后台服务实例。
    /// </summary>
    /// <param name="options">系统完整性配置选项。</param>
    /// <param name="configuration">应用配置对象。</param>
    /// <param name="serviceScopeFactory">作用域工厂。</param>
    /// <param name="logger">日志记录器。</param>
    /// <param name="hostEnvironment">宿主环境。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public SystemIntegrityWorker(IOptions<SystemIntegrityOptions> options, IConfiguration configuration, IServiceScopeFactory serviceScopeFactory, ILogger<SystemIntegrityWorker> logger, IHostEnvironment hostEnvironment, ISystemSecurityDetectionStore detectionStore, ISystemIntegrityPolicyStore policyStore, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null, IRuntimeComponentHealthRegistry? runtimeComponentHealthRegistry = null, IComponentRecoveryRegistry? componentRecoveryRegistry = null)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _contentRootPath = hostEnvironment?.ContentRootPath ?? throw new ArgumentNullException(nameof(hostEnvironment));
        _detectionStore = detectionStore ?? throw new ArgumentNullException(nameof(detectionStore));
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
        _runtimeComponentHealthRegistry = runtimeComponentHealthRegistry;
        componentRecoveryRegistry?.Register(new ComponentRecoveryRegistration(
            "SystemIntegrityWorker",
            ComponentRecoveryKind.RestartWorker,
            "Platform",
            ResetWorkerStateAsync,
            VerifyWorkerStateAsync));
    }

    /// <summary>
    /// 执行后台检测循环。
    /// </summary>
    /// <param name="stoppingToken">停止令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecuteOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "system integrity loop failed");
            }

            try
            {
                int intervalSeconds = _options.EvaluationIntervalSeconds > 0 ? _options.EvaluationIntervalSeconds : 60;
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

    }

    /// <summary>
    /// 执行一次系统完整性检测。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task ExecuteOnceAsync(CancellationToken cancellationToken = default)
    {
        DateTime startedAtUtc = _timeProvider.UtcNow;
        _runtimeComponentHealthRegistry?.ReportHeartbeat("SystemIntegrityWorker", RuntimeComponentType.BackgroundWorker, startedAtUtc, "evaluation-started");
        if (!_options.Enabled)
        {
            return;
        }

        (bool auditChainValid, string auditReason) = await ValidateAuditChainAsync(cancellationToken);
        if (!auditChainValid)
        {
            await HandleIntegritySignalAsync("security_audit_chain_invalid", auditReason, "audit-chain", "system_integrity.audit_chain", cancellationToken);
        }

        Dictionary<string, string> currentConfigurationFingerprints = CaptureConfigurationFingerprints();
        Dictionary<string, string> currentFileFingerprints = CaptureFileFingerprints();
        Dictionary<string, string> currentTableFingerprints = await CaptureTableFingerprintsAsync(cancellationToken);
        if (!_baselineInitialized)
        {
            InitializeBaseline(currentConfigurationFingerprints, currentFileFingerprints, currentTableFingerprints);
            return;
        }

        foreach (var item in currentConfigurationFingerprints)
        {
            if (_configurationFingerprints.TryGetValue(item.Key, out string? baseline) && !string.Equals(baseline, item.Value, StringComparison.Ordinal))
            {
                await HandleIntegritySignalAsync("protected_configuration_changed", $"检测到关键配置节 {item.Key} 发生变化。", item.Key, $"system_integrity.config:{item.Key}", cancellationToken);
            }
        }

        foreach (var item in currentFileFingerprints)
        {
            if (_fileFingerprints.TryGetValue(item.Key, out string? baseline) && !string.Equals(baseline, item.Value, StringComparison.Ordinal))
            {
                await HandleIntegritySignalAsync("protected_file_changed", $"检测到关键文件 {item.Key} 发生变化。", item.Key, $"system_integrity.file:{item.Key}", cancellationToken);
            }
        }

        foreach (var item in currentTableFingerprints)
        {
            if (_tableFingerprints.TryGetValue(item.Key, out string? baseline) && !string.Equals(baseline, item.Value, StringComparison.Ordinal))
            {
                await HandleIntegritySignalAsync("protected_table_changed", $"检测到关键表 {item.Key} 的数据指纹发生变化。", item.Key, $"system_integrity.table:{item.Key}", cancellationToken);
            }
        }

        long progressValue = Interlocked.Increment(ref _completedEvaluations);
        double latencyMs = (_timeProvider.UtcNow - startedAtUtc).TotalMilliseconds;
        _runtimeComponentHealthRegistry?.ReportProgress("SystemIntegrityWorker", RuntimeComponentType.BackgroundWorker, progressValue, _timeProvider.UtcNow, null, latencyMs, "evaluation-completed");
    }

    /// <summary>
    /// 初始化完整性基线。
    /// </summary>
    /// <param name="configurationFingerprints">配置指纹集合。</param>
    /// <param name="fileFingerprints">文件指纹集合。</param>
    /// <param name="tableFingerprints">表指纹集合。</param>
    private void InitializeBaseline(Dictionary<string, string> configurationFingerprints, Dictionary<string, string> fileFingerprints, Dictionary<string, string> tableFingerprints)
    {
        _configurationFingerprints.Clear();
        _fileFingerprints.Clear();
        _tableFingerprints.Clear();

        foreach (var item in configurationFingerprints)
        {
            _configurationFingerprints[item.Key] = item.Value;
        }

        foreach (var item in fileFingerprints)
        {
            _fileFingerprints[item.Key] = item.Value;
        }

        foreach (var item in tableFingerprints)
        {
            _tableFingerprints[item.Key] = item.Value;
        }

        _baselineInitialized = true;
    }

    /// <summary>
    /// 采集关键配置节的当前指纹。
    /// </summary>
    /// <returns>配置指纹集合。</returns>
    private Dictionary<string, string> CaptureConfigurationFingerprints()
    {
        Dictionary<string, string> fingerprints = new(StringComparer.OrdinalIgnoreCase);
        foreach (string sectionName in _options.ProtectedConfigurationSections)
        {
            IEnumerable<KeyValuePair<string, string?>> sectionValues = _configuration.GetSection(sectionName)
                .AsEnumerable()
                .OrderBy(item => item.Key, StringComparer.Ordinal);
            string canonical = string.Join("\n", sectionValues.Select(item => $"{item.Key}={item.Value}"));
            fingerprints[sectionName] = HashHelper.Sha256(canonical);
        }

        return fingerprints;
    }

    /// <summary>
    /// 采集关键文件的当前指纹。
    /// </summary>
    /// <returns>文件指纹集合。</returns>
    private Dictionary<string, string> CaptureFileFingerprints()
    {
        Dictionary<string, string> fingerprints = new(StringComparer.OrdinalIgnoreCase);
        foreach (string filePath in _options.ProtectedFilePaths)
        {
            string normalizedPath = ResolvePath(filePath);
            if (!File.Exists(normalizedPath))
            {
                fingerprints[filePath] = "missing";
                continue;
            }

            byte[] fileBytes = File.ReadAllBytes(normalizedPath);
            fingerprints[filePath] = HashHelper.Sha256(fileBytes);
        }

        return fingerprints;
    }

    /// <summary>
    /// 采集关键表的当前指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表指纹集合。</returns>
    private async Task<Dictionary<string, string>> CaptureTableFingerprintsAsync(CancellationToken cancellationToken)
    {
        Dictionary<string, string> fingerprints = new(StringComparer.OrdinalIgnoreCase);
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (string tableName in _options.ProtectedTables)
        {
            fingerprints[tableName] = await CaptureTableFingerprintAsync(dbContext, tableName, cancellationToken);
        }

        return fingerprints;
    }

    /// <summary>
    /// 采集单个关键表的当前指纹。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="tableName">表名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表指纹值。</returns>
    private static async Task<string> CaptureTableFingerprintAsync(AppDbContext dbContext, string tableName, CancellationToken cancellationToken)
    {
        List<string> rows = tableName switch
        {
            "AdminKeys" => await dbContext.AdminKeys
                .OrderBy(item => item.Id)
                .Select(item => $"{item.Id}|{item.KeyHash}|{item.IsRevoked}|{FormatDate(item.ExpiresAt)}|{FormatDate(item.UpdatedAt)}")
                .ToListAsync(cancellationToken),
            "RoleDefinitions" => await dbContext.RoleDefinitions
                .OrderBy(item => item.Id)
                .Select(item => $"{item.Id}|{item.RoleName}|{item.DataScope}|{item.Description}|{FormatDate(item.UpdatedAt)}")
                .ToListAsync(cancellationToken),
            "RolePermissionBindings" => await dbContext.RolePermissionBindings
                .OrderBy(item => item.Id)
                .Select(item => $"{item.Id}|{item.RoleName}|{item.PermissionName}|{item.ResourceId}|{FormatDate(item.UpdatedAt)}")
                .ToListAsync(cancellationToken),
            "PermissionResources" => await dbContext.PermissionResources
                .OrderBy(item => item.Id)
                .Select(item => $"{item.Id}|{item.ResourceKey}|{item.Name}|{item.Module}|{item.PermissionName}|{item.ParentId}|{FormatDate(item.UpdatedAt)}")
                .ToListAsync(cancellationToken),
            "SystemProtectionStates" => await dbContext.SystemProtectionStates
                .OrderBy(item => item.Id)
                .Select(item => $"{item.Id}|{item.Name}|{item.Mode}|{item.Reason}|{FormatDate(item.UpdatedAt)}")
                .ToListAsync(cancellationToken),
            _ => throw new InvalidOperationException($"unsupported protected table: {tableName}")
        };
        string canonical = string.Join("\n", rows);
        return HashHelper.Sha256(canonical);
    }

    /// <summary>
    /// 校验安全审计日志链完整性。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>校验结果与原因。</returns>
    private async Task<(bool IsValid, string Reason)> ValidateAuditChainAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logs = await dbContext.SecurityAuditLogs
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
        string previousChainHash = string.Empty;
        foreach (var log in logs)
        {
            string payloadHash = HashHelper.Sha256(log.Payload);
            if (!string.Equals(payloadHash, log.PayloadHash, StringComparison.Ordinal))
            {
                return (false, $"安全审计日志 {log.Id} 的负载哈希校验失败。");
            }

            if (!string.Equals(previousChainHash, log.PreviousChainHash, StringComparison.Ordinal))
            {
                return (false, $"安全审计日志 {log.Id} 的链前驱哈希不匹配。");
            }

            string chainHash = HashHelper.Sha256($"{log.OutboxId}|{log.EventType}|{payloadHash}|{log.LoggedAtUtc:O}|{previousChainHash}");
            if (!string.Equals(chainHash, log.ChainHash, StringComparison.Ordinal))
            {
                return (false, $"安全审计日志 {log.Id} 的链哈希校验失败。");
            }

            string signature = HashHelper.Sha256($"{chainHash}|{log.EventType}|{log.OutboxId}");
            if (!string.Equals(log.SignatureAlgorithm, AuditSignatureAlgorithm, StringComparison.Ordinal)
                || !string.Equals(signature, log.Signature, StringComparison.Ordinal))
            {
                return (false, $"安全审计日志 {log.Id} 的签名摘要校验失败。");
            }

            previousChainHash = log.ChainHash;
        }

        return (true, string.Empty);
    }

    /// <summary>
    /// 触发完整性信号并写入日志。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="alertId">告警标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task HandleIntegritySignalAsync(string signalName, string reason, string target, string alertId, CancellationToken cancellationToken)
    {
        (bool shouldSuppress, string suppressionReason) = ShouldSuppressSignal(signalName, target);
        RecordDetection(signalName, reason, target, shouldSuppress, suppressionReason);

        if (shouldSuppress || !TryLogAlert(alertId, signalName, reason))
        {
            return;
        }

        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "system-integrity",
                signalName,
                reason,
                SystemProtectionMode.EmergencyLocked,
                1,
                _timeProvider.UtcNow),
            cancellationToken);
    }

    /// <summary>
    /// 判断完整性信号是否应被抑制。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="target">目标标识。</param>
    /// <returns>是否抑制及抑制原因。</returns>
    private (bool ShouldSuppress, string Reason) ShouldSuppressSignal(string signalName, string target)
    {
        if (IsWhitelisted(signalName, target))
        {
            return (true, "matched whitelist");
        }

        if (IsWithinMaintenanceWindow(target, out string maintenanceReason))
        {
            return (true, maintenanceReason);
        }

        return (false, string.Empty);
    }

    /// <summary>
    /// 判断目标是否命中静态白名单。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="target">目标标识。</param>
    /// <returns>是否命中白名单。</returns>
    private bool IsWhitelisted(string signalName, string target)
    {
        SystemIntegrityPolicySnapshot policy = _policyStore.GetCurrent();
        string[] whitelist = signalName switch
        {
            "protected_configuration_changed" => policy.AllowedConfigurationChanges.ToArray(),
            "protected_file_changed" => policy.AllowedFileChanges.ToArray(),
            "protected_table_changed" => policy.AllowedTableChanges.ToArray(),
            _ => Array.Empty<string>()
        };

        return whitelist.Any(item => string.Equals(item, target, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 判断当前是否处于允许该目标变更的维护窗口。
    /// </summary>
    /// <param name="target">目标标识。</param>
    /// <param name="reason">抑制原因。</param>
    /// <returns>是否处于维护窗口。</returns>
    private bool IsWithinMaintenanceWindow(string target, out string reason)
    {
        DateTime utcNow = _timeProvider.UtcNow;
        foreach (SystemIntegrityMaintenanceWindow window in _policyStore.GetCurrent().MaintenanceWindows)
        {
            if (window.StartUtc == default || window.EndUtc == default || utcNow < window.StartUtc || utcNow > window.EndUtc)
            {
                continue;
            }

            if (window.AllowedTargets.Count == 0 || window.AllowedTargets.Any(item => string.Equals(item, target, StringComparison.OrdinalIgnoreCase)))
            {
                reason = string.IsNullOrWhiteSpace(window.Reason) ? "matched maintenance window" : $"matched maintenance window: {window.Reason}";
                return true;
            }
        }

        reason = string.Empty;
        return false;
    }

    /// <summary>
    /// 记录检测事件。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <param name="target">目标标识。</param>
    /// <param name="suppressed">是否已抑制。</param>
    /// <param name="suppressionReason">抑制原因。</param>
    private void RecordDetection(string signalName, string reason, string target, bool suppressed, string suppressionReason)
    {
        _detectionStore.Record(new SystemSecurityDetectionEntry(
            "system-integrity",
            signalName,
            reason,
            target,
            suppressed,
            suppressed ? suppressionReason : null,
            _timeProvider.UtcNow));
    }

    /// <summary>
    /// 记录完整性告警日志并返回是否真正触发。
    /// </summary>
    /// <param name="alertId">告警标识。</param>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">触发原因。</param>
    /// <returns>是否真正触发。</returns>
    private bool TryLogAlert(string alertId, string signalName, string reason)
    {
        DateTime utcNow = _timeProvider.UtcNow;
        int suppressionWindowSeconds = _options.SuppressionWindowSeconds > 0 ? _options.SuppressionWindowSeconds : 300;
        if (_lastAlertUtcById.TryGetValue(alertId, out DateTime lastAlertUtc)
            && utcNow - lastAlertUtc < TimeSpan.FromSeconds(suppressionWindowSeconds))
        {
            return false;
        }

        _lastAlertUtcById[alertId] = utcNow;
        _logger.LogWarning(
            "system integrity alert triggered. alert_id={AlertId}, signal={SignalName}, reason={Reason}",
            alertId,
            signalName,
            reason);
        return true;
    }

    /// <summary>
    /// 解析文件路径。
    /// </summary>
    /// <param name="path">原始路径。</param>
    /// <returns>解析后的绝对路径。</returns>
    private string ResolvePath(string path)
    {
        return Path.IsPathRooted(path)
            ? path
            : Path.Combine(_contentRootPath, path);
    }

    /// <summary>
    /// 格式化时间字段。
    /// </summary>
    /// <param name="value">时间值。</param>
    /// <returns>格式化后的文本。</returns>
    private static string FormatDate(DateTime? value)
    {
        return value?.ToUniversalTime().ToString("O") ?? string.Empty;
    }

    /// <summary>
    /// 重置完整性检测器内部状态并要求重新建立基线。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置结果描述。</returns>
    private Task<string> ResetWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            _configurationFingerprints.Clear();
            _fileFingerprints.Clear();
            _tableFingerprints.Clear();
            _lastAlertUtcById.Clear();
            _baselineInitialized = false;
        }

        return Task.FromResult("system integrity baseline reset");
    }

    /// <summary>
    /// 验证完整性检测器状态是否已重置。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否验证成功。</returns>
    private Task<bool> VerifyWorkerStateAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        lock (_stateSyncRoot)
        {
            return Task.FromResult(
                !_baselineInitialized
                && _configurationFingerprints.Count == 0
                && _fileFingerprints.Count == 0
                && _tableFingerprints.Count == 0
                && _lastAlertUtcById.Count == 0);
        }
    }
}
