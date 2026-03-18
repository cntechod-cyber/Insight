using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Handlers;

/// <summary>
/// 新增或更新用户扩展资料值引用命令处理器。
/// </summary>
public sealed class UpsertUserProfileValueReferenceCommandHandler : ICommandHandler<UpsertUserProfileValueReferenceCommand, UserProfileValueReferenceSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 引用仓储。
    /// </summary>
    private readonly IRepository<UserProfileValueReference, int> _referenceRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化新增或更新用户扩展资料值引用命令处理器实例。
    /// </summary>
    public UpsertUserProfileValueReferenceCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _referenceRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserProfileValueReference, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理新增或更新用户扩展资料值引用命令。
    /// </summary>
    public async Task<IResult<UserProfileValueReferenceSummary>> HandleAsync(UpsertUserProfileValueReferenceCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ConsumerModuleName))
        {
            return Result<UserProfileValueReferenceSummary>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserProfileValueReferenceSummary>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.FieldCode))
        {
            return Result<UserProfileValueReferenceSummary>.Fail("字段编码不能为空。", "USER_PROFILE_FIELD_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.BusinessType))
        {
            return Result<UserProfileValueReferenceSummary>.Fail("业务类型不能为空。", "USER_PROFILE_REFERENCE_TYPE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.BusinessId))
        {
            return Result<UserProfileValueReferenceSummary>.Fail("业务标识不能为空。", "USER_PROFILE_REFERENCE_ID_REQUIRED");
        }

        string normalizedModuleName = command.ConsumerModuleName.Trim();
        string normalizedUserId = command.UserId.Trim();
        string normalizedFieldCode = await UserProfileFieldCodeResolver.ResolveAsync(_dbContext, normalizedModuleName, command.FieldCode.Trim(), cancellationToken);
        string normalizedBusinessType = command.BusinessType.Trim();
        string normalizedBusinessId = command.BusinessId.Trim();

        UserProfileValueReference? entity = await _dbContext.UserProfileValueReferences
            .FirstOrDefaultAsync(
                item => item.ModuleName == normalizedModuleName
                    && item.UserId == normalizedUserId
                    && item.FieldCode == normalizedFieldCode
                    && item.BusinessType == normalizedBusinessType
                    && item.BusinessId == normalizedBusinessId
                    && !item.IsDeleted,
                cancellationToken);
        if (entity == null)
        {
            entity = new UserProfileValueReference
            {
                ModuleName = normalizedModuleName,
                UserId = normalizedUserId,
                FieldCode = normalizedFieldCode,
                BusinessType = normalizedBusinessType,
                BusinessId = normalizedBusinessId,
                CreatedAt = _timeProvider.UtcNow,
                CreatedBy = "system"
            };
            await _referenceRepository.AddAsync(entity, cancellationToken);
        }

        UserProfileValueReferenceSummary summary = new(entity.ModuleName, entity.UserId, entity.FieldCode, entity.BusinessType, entity.BusinessId);
        return Result<UserProfileValueReferenceSummary>.Success(summary);
    }
}
