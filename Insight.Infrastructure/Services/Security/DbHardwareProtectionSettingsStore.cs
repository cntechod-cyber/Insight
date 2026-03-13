using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Options;
using Insight.Models.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 基于数据库的硬件保护设置存储实现。
/// </summary>
public sealed class DbHardwareProtectionSettingsStore : IHardwareProtectionSettingsStore
{
    /// <summary>
    /// 当前设置记录名称。
    /// </summary>
    private const string CurrentSettingsName = "Current";

    /// <summary>
    /// 服务作用域工厂。
    /// </summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// 默认硬件完整性配置。
    /// </summary>
    private readonly HardwareIntegrityOptions _hardwareIntegrityOptions;

    /// <summary>
    /// 默认文件完整性配置。
    /// </summary>
    private readonly FileIntegrityBaselineOptions _fileIntegrityOptions;

    /// <summary>
    /// 默认硬件看门狗配置。
    /// </summary>
    private readonly HardwareWatchdogOptions _hardwareWatchdogOptions;

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 初始化数据库硬件保护设置存储实例。
    /// </summary>
    /// <param name="scopeFactory">服务作用域工厂。</param>
    /// <param name="hardwareIntegrityOptions">默认硬件完整性配置。</param>
    /// <param name="fileIntegrityOptions">默认文件完整性配置。</param>
    /// <param name="hardwareWatchdogOptions">默认硬件看门狗配置。</param>
    public DbHardwareProtectionSettingsStore(
        IServiceScopeFactory scopeFactory,
        IOptions<HardwareIntegrityOptions> hardwareIntegrityOptions,
        IOptions<FileIntegrityBaselineOptions> fileIntegrityOptions,
        IOptions<HardwareWatchdogOptions> hardwareWatchdogOptions)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _hardwareIntegrityOptions = hardwareIntegrityOptions?.Value ?? throw new ArgumentNullException(nameof(hardwareIntegrityOptions));
        _fileIntegrityOptions = fileIntegrityOptions?.Value ?? throw new ArgumentNullException(nameof(fileIntegrityOptions));
        _hardwareWatchdogOptions = hardwareWatchdogOptions?.Value ?? throw new ArgumentNullException(nameof(hardwareWatchdogOptions));
    }

    /// <summary>
    /// 获取当前生效的硬件保护设置快照。
    /// </summary>
    /// <returns>硬件保护设置快照。</returns>
    public HardwareProtectionSettingsSnapshot GetCurrent()
    {
        lock (_syncRoot)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            HardwareProtectionSettings? entity = dbContext.HardwareProtectionSettings
                .FirstOrDefault(item => item.Name == CurrentSettingsName);
            return entity == null ? CreateDefaultSnapshot() : MapToSnapshot(entity);
        }
    }

    /// <summary>
    /// 保存硬件保护设置快照。
    /// </summary>
    /// <param name="snapshot">设置快照。</param>
    /// <param name="changedBy">变更执行人。</param>
    /// <param name="updatedAtUtc">变更时间（UTC）。</param>
    public void SetCurrent(HardwareProtectionSettingsSnapshot snapshot, string? changedBy, DateTime updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        string normalizedChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "system" : changedBy.Trim();
        lock (_syncRoot)
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            HardwareProtectionSettings? entity = dbContext.HardwareProtectionSettings
                .FirstOrDefault(item => item.Name == CurrentSettingsName);
            if (entity == null)
            {
                entity = new HardwareProtectionSettings
                {
                    Name = CurrentSettingsName,
                    CreatedAt = updatedAtUtc,
                    CreatedBy = normalizedChangedBy
                };
                dbContext.HardwareProtectionSettings.Add(entity);
            }

            entity.HardwareGuardEnabled = snapshot.HardwareGuardEnabled;
            entity.HardwareValidationEnabled = snapshot.HardwareValidationEnabled;
            entity.RuntimeFileIntegrityCheckEnabled = snapshot.RuntimeFileIntegrityCheckEnabled;
            entity.FailClosedOnCheckError = snapshot.FailClosedOnCheckError;
            entity.HardwareBaselineFilePath = snapshot.HardwareBaselineFilePath;
            entity.AutoInitializeHardwareBaseline = snapshot.AutoInitializeHardwareBaseline;
            entity.FileIntegrityEnabled = snapshot.FileIntegrityEnabled;
            entity.FailStartupOnIntegrityViolation = snapshot.FailStartupOnIntegrityViolation;
            entity.FileIntegrityBaselineFilePath = snapshot.FileIntegrityBaselineFilePath;
            entity.FileIntegrityMaxReportedIssues = snapshot.FileIntegrityMaxReportedIssues;
            entity.HardwareWatchdogEnabled = snapshot.HardwareWatchdogEnabled;
            entity.HardwareWatchdogIntervalSeconds = snapshot.HardwareWatchdogIntervalSeconds;
            entity.HardwareWatchdogMissedHeartbeatThreshold = snapshot.HardwareWatchdogMissedHeartbeatThreshold;
            entity.UpdatedAtUtc = updatedAtUtc;
            entity.UpdatedAt = updatedAtUtc;
            entity.UpdatedBy = normalizedChangedBy;
            dbContext.SaveChanges();
        }
    }

    /// <summary>
    /// 创建默认设置快照。
    /// </summary>
    /// <returns>默认设置快照。</returns>
    private HardwareProtectionSettingsSnapshot CreateDefaultSnapshot()
    {
        return new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = _fileIntegrityOptions.Enabled,
            FailClosedOnCheckError = true,
            HardwareBaselineFilePath = _hardwareIntegrityOptions.BaselineFilePath,
            AutoInitializeHardwareBaseline = _hardwareIntegrityOptions.AutoInitializeBaseline,
            FileIntegrityEnabled = _fileIntegrityOptions.Enabled,
            FailStartupOnIntegrityViolation = _fileIntegrityOptions.FailStartupOnIntegrityViolation,
            FileIntegrityBaselineFilePath = _fileIntegrityOptions.BaselineFilePath,
            FileIntegrityMaxReportedIssues = _fileIntegrityOptions.MaxReportedIssues,
            HardwareWatchdogEnabled = _hardwareWatchdogOptions.Enabled,
            HardwareWatchdogIntervalSeconds = _hardwareWatchdogOptions.IntervalSeconds,
            HardwareWatchdogMissedHeartbeatThreshold = _hardwareWatchdogOptions.MissedHeartbeatThreshold,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedBy = "configuration"
        };
    }

    /// <summary>
    /// 将实体映射为设置快照。
    /// </summary>
    /// <param name="entity">设置实体。</param>
    /// <returns>设置快照。</returns>
    private static HardwareProtectionSettingsSnapshot MapToSnapshot(HardwareProtectionSettings entity)
    {
        return new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = entity.HardwareGuardEnabled,
            HardwareValidationEnabled = entity.HardwareValidationEnabled,
            RuntimeFileIntegrityCheckEnabled = entity.RuntimeFileIntegrityCheckEnabled,
            FailClosedOnCheckError = entity.FailClosedOnCheckError,
            HardwareBaselineFilePath = entity.HardwareBaselineFilePath,
            AutoInitializeHardwareBaseline = entity.AutoInitializeHardwareBaseline,
            FileIntegrityEnabled = entity.FileIntegrityEnabled,
            FailStartupOnIntegrityViolation = entity.FailStartupOnIntegrityViolation,
            FileIntegrityBaselineFilePath = entity.FileIntegrityBaselineFilePath,
            FileIntegrityMaxReportedIssues = entity.FileIntegrityMaxReportedIssues,
            HardwareWatchdogEnabled = entity.HardwareWatchdogEnabled,
            HardwareWatchdogIntervalSeconds = entity.HardwareWatchdogIntervalSeconds,
            HardwareWatchdogMissedHeartbeatThreshold = entity.HardwareWatchdogMissedHeartbeatThreshold,
            UpdatedAtUtc = entity.UpdatedAtUtc,
            UpdatedBy = string.IsNullOrWhiteSpace(entity.UpdatedBy) ? entity.CreatedBy : entity.UpdatedBy
        };
    }
}