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
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpdateSystemIntegrityPolicyCommandHandler(ISystemIntegrityPolicyStore policyStore, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _policyStore = policyStore ?? throw new ArgumentNullException(nameof(policyStore));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理命令并保存系统完整性策略。
    /// </summary>
    /// <param name="command">命令对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存后的策略快照。</returns>
    public Task<IResult<SystemIntegrityPolicySnapshot>> HandleAsync(UpdateSystemIntegrityPolicyCommand command, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        SystemIntegrityPolicySnapshot snapshot = new(
            command.AllowedConfigurationChanges.ToArray(),
            command.AllowedFileChanges.ToArray(),
            command.AllowedTableChanges.ToArray(),
            command.MaintenanceWindows.ToArray(),
            _timeProvider.UtcNow,
            string.IsNullOrWhiteSpace(command.UpdatedBy) ? "system" : command.UpdatedBy.Trim());
        _policyStore.Save(snapshot);
        _ = _unitOfWork;
        IResult<SystemIntegrityPolicySnapshot> result = Result<SystemIntegrityPolicySnapshot>.Success(snapshot);
        return Task.FromResult(result);
    }
}
