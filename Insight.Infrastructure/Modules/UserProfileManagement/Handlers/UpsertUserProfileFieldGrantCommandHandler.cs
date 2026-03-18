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
/// 新增或更新用户扩展资料字段模块授权命令处理器。
/// </summary>
public sealed class UpsertUserProfileFieldGrantCommandHandler : ICommandHandler<UpsertUserProfileFieldGrantCommand, UserProfileFieldGrantSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 字段授权仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldGrant, int> _grantRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化新增或更新用户扩展资料字段模块授权命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpsertUserProfileFieldGrantCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _grantRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserProfileFieldGrant, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理新增或更新字段模块授权命令。
    /// </summary>
    /// <param name="command">命令参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>字段授权摘要结果。</returns>
    public async Task<IResult<UserProfileFieldGrantSummary>> HandleAsync(UpsertUserProfileFieldGrantCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ConsumerModuleName))
        {
            return Result<UserProfileFieldGrantSummary>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.FieldCode))
        {
            return Result<UserProfileFieldGrantSummary>.Fail("字段编码不能为空。", "USER_PROFILE_FIELD_CODE_REQUIRED");
        }

        string normalizedModuleName = command.ConsumerModuleName.Trim();
        string normalizedFieldCode = command.FieldCode.Trim();
        bool fieldExists = await _dbContext.UserProfileFieldDefinitions.AnyAsync(
            item => item.FieldCode == normalizedFieldCode && !item.IsDeleted,
            cancellationToken);
        if (!fieldExists)
        {
            return Result<UserProfileFieldGrantSummary>.Fail("字段定义不存在。", "USER_PROFILE_FIELD_NOT_FOUND");
        }

        UserProfileFieldGrant? entity = await _dbContext.UserProfileFieldGrants
            .FirstOrDefaultAsync(
                item => item.ModuleName == normalizedModuleName && item.FieldCode == normalizedFieldCode && !item.IsDeleted,
                cancellationToken);
        DateTime utcNow = _timeProvider.UtcNow;
        if (entity == null)
        {
            entity = new UserProfileFieldGrant
            {
                ModuleName = normalizedModuleName,
                FieldCode = normalizedFieldCode,
                CanRead = command.CanRead,
                CanWrite = command.CanWrite,
                IsEnabled = command.IsEnabled,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _grantRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity.CanRead = command.CanRead;
            entity.CanWrite = command.CanWrite;
            entity.IsEnabled = command.IsEnabled;
            entity.UpdatedAt = utcNow;
            entity.UpdatedBy = "system";
            await _grantRepository.UpdateAsync(entity, cancellationToken);
        }

        UserProfileFieldGrantSummary summary = new(
            entity.ModuleName,
            entity.FieldCode,
            entity.CanRead,
            entity.CanWrite,
            entity.IsEnabled);
        return Result<UserProfileFieldGrantSummary>.Success(summary);
    }
}
