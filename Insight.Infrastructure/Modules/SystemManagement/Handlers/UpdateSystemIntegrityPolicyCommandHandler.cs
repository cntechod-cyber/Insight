using System.Text.Json;
using Insight.Application.Modules.AuditOutbox.Interfaces;
using Insight.Application.Modules.SystemManagement.Commands;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Infrastructure.Modules.SystemManagement.Handlers;

/// <summary>
/// 更新系统完整性策略命令处理器。
/// </summary>
public sealed class UpdateSystemIntegrityPolicyCommandHandler : ICommandHandler<UpdateSystemIntegrityPolicyCommand, SystemIntegrityPolicySnapshot>
{
    /// <summary>
    /// 系统完整性策略存储接口。
    /// </summary>
    private readonly ISystemIntegrityPolicyStore _policyStore;

    /// <summary>
    /// 审计 Outbox 写入器。
    /// </summary>
    private readonly IAuditOutboxWriter _auditOutboxWriter;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// 初始化命令处理器实例。
    /// </summary>
    /// <param name="policyStore">系统完整性策略存储接口。</param>
    /// <param name="auditOutboxWriter">审计 Outbox 写入器。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpdateSystemIntegrityPolicyCommandHandler(ISystemIntegrityPolicyStore policyStore, IAuditOutboxWriter auditOutboxWriter, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
        _auditOutboxWriter = auditOutboxWriter ?? throw new ArgumentNullException(nameof(auditOutboxWriter));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理命令并保存系统完整性策略。
    /// </summary>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存后的策略快照。</returns>
    public async Task<IResult<SystemIntegrityPolicySnapshot>> HandleAsync(UpdateSystemIntegrityPolicyCommand command, CancellationToken cancellationToken = default)
    {
        SystemIntegrityPolicySnapshot previousSnapshot = _policyStore.GetCurrent();
        SystemIntegrityPolicySnapshot snapshot = new(
            command.AllowedConfigurationChanges.ToArray(),
            command.AllowedFileChanges.ToArray(),
            command.AllowedTableChanges.ToArray(),
            command.MaintenanceWindows.ToArray(),
            _timeProvider.UtcNow,
            string.IsNullOrWhiteSpace(command.UpdatedBy) ? "system" : command.UpdatedBy.Trim());
        _policyStore.Save(snapshot);
        await _auditOutboxWriter.WriteAsync(
            "SystemIntegrityPolicy.Updated",
            BuildAuditPayload(previousSnapshot, snapshot),
            cancellationToken);
        _ = _unitOfWork;
        return Result<SystemIntegrityPolicySnapshot>.Success(snapshot);
    }

    /// <summary>
    /// 构建完整性策略变更审计负载。
    /// </summary>
    /// <param name="previousSnapshot">变更前策略快照。</param>
    /// <param name="currentSnapshot">变更后策略快照。</param>
    /// <returns>JSON 格式的审计负载。</returns>
    private static string BuildAuditPayload(SystemIntegrityPolicySnapshot previousSnapshot, SystemIntegrityPolicySnapshot currentSnapshot)
    {
        return JsonSerializer.Serialize(new
        {
            Category = "system-security-policy",
            PolicyType = "system-integrity",
            ChangedAtUtc = currentSnapshot.UpdatedAtUtc,
            ChangedBy = currentSnapshot.UpdatedBy,
            Before = new
            {
                previousSnapshot.AllowedConfigurationChanges,
                previousSnapshot.AllowedFileChanges,
                previousSnapshot.AllowedTableChanges,
                previousSnapshot.MaintenanceWindows
            },
            After = new
            {
                currentSnapshot.AllowedConfigurationChanges,
                currentSnapshot.AllowedFileChanges,
                currentSnapshot.AllowedTableChanges,
                currentSnapshot.MaintenanceWindows
            }
        });
    }
}
