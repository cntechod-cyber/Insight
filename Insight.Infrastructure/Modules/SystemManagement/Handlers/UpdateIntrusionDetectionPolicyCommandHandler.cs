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
/// 更新入侵检测策略命令处理器。
/// </summary>
public sealed class UpdateIntrusionDetectionPolicyCommandHandler : ICommandHandler<UpdateIntrusionDetectionPolicyCommand, IntrusionDetectionPolicySnapshot>
{
    /// <summary>
    /// 入侵检测策略存储接口。
    /// </summary>
    private readonly IIntrusionDetectionPolicyStore _policyStore;

    /// <summary>
    /// 审计 Outbox 写入器。
    /// </summary>
    private readonly IAuditOutboxWriter _auditOutboxWriter;

    /// <summary>
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化命令处理器实例。
    /// </summary>
    /// <param name="policyStore">入侵检测策略存储接口。</param>
    /// <param name="auditOutboxWriter">审计 Outbox 写入器。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpdateIntrusionDetectionPolicyCommandHandler(IIntrusionDetectionPolicyStore policyStore, IAuditOutboxWriter auditOutboxWriter, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
        _auditOutboxWriter = auditOutboxWriter ?? throw new ArgumentNullException(nameof(auditOutboxWriter));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理命令并保存入侵检测策略。
    /// </summary>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存后的策略快照。</returns>
    public async Task<IResult<IntrusionDetectionPolicySnapshot>> HandleAsync(UpdateIntrusionDetectionPolicyCommand command, CancellationToken cancellationToken = default)
    {
        IntrusionDetectionPolicySnapshot previousSnapshot = _policyStore.GetCurrent();
        IntrusionDetectionPolicySnapshot snapshot = new(
            command.TrustedClientIps.ToArray(),
            command.InternalScannerTokens.ToArray(),
            command.AllowedProbePaths.ToArray(),
            _timeProvider.UtcNow,
            string.IsNullOrWhiteSpace(command.UpdatedBy) ? "system" : command.UpdatedBy.Trim());
        _policyStore.Save(snapshot);
        await _auditOutboxWriter.WriteAsync(
            "IntrusionDetectionPolicy.Updated",
            BuildAuditPayload(previousSnapshot, snapshot),
            cancellationToken);
        _ = _unitOfWork;
        return Result<IntrusionDetectionPolicySnapshot>.Success(snapshot);
    }

    /// <summary>
    /// 构建入侵检测策略变更审计负载。
    /// </summary>
    /// <param name="previousSnapshot">变更前策略快照。</param>
    /// <param name="currentSnapshot">变更后策略快照。</param>
    /// <returns>JSON 格式的审计负载。</returns>
    private static string BuildAuditPayload(IntrusionDetectionPolicySnapshot previousSnapshot, IntrusionDetectionPolicySnapshot currentSnapshot)
    {
        return JsonSerializer.Serialize(new
        {
            Category = "system-security-policy",
            PolicyType = "intrusion-detection",
            ChangedAtUtc = currentSnapshot.UpdatedAtUtc,
            ChangedBy = currentSnapshot.UpdatedBy,
            Before = new
            {
                previousSnapshot.TrustedClientIps,
                previousSnapshot.InternalScannerTokens,
                previousSnapshot.AllowedProbePaths
            },
            After = new
            {
                currentSnapshot.TrustedClientIps,
                currentSnapshot.InternalScannerTokens,
                currentSnapshot.AllowedProbePaths
            }
        });
    }
}
