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
/// 新增或更新用户扩展资料字段别名映射命令处理器。
/// </summary>
public sealed class UpsertUserProfileFieldAliasCommandHandler : ICommandHandler<UpsertUserProfileFieldAliasCommand, UserProfileFieldAliasSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 字段别名映射仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldAlias, int> _aliasRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化新增或更新字段别名映射命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpsertUserProfileFieldAliasCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _aliasRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserProfileFieldAlias, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理新增或更新字段别名映射命令。
    /// </summary>
    /// <param name="command">命令参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>字段别名映射摘要结果。</returns>
    public async Task<IResult<UserProfileFieldAliasSummary>> HandleAsync(UpsertUserProfileFieldAliasCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ConsumerModuleName))
        {
            return Result<UserProfileFieldAliasSummary>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.AliasCode))
        {
            return Result<UserProfileFieldAliasSummary>.Fail("字段别名不能为空。", "USER_PROFILE_ALIAS_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.FieldCode))
        {
            return Result<UserProfileFieldAliasSummary>.Fail("字段编码不能为空。", "USER_PROFILE_FIELD_CODE_REQUIRED");
        }

        string normalizedModuleName = command.ConsumerModuleName.Trim();
        string normalizedAliasCode = command.AliasCode.Trim();
        string normalizedFieldCode = command.FieldCode.Trim();
        bool fieldExists = await _dbContext.UserProfileFieldDefinitions.AnyAsync(
            item => item.FieldCode == normalizedFieldCode && !item.IsDeleted,
            cancellationToken);
        if (!fieldExists)
        {
            return Result<UserProfileFieldAliasSummary>.Fail("字段定义不存在。", "USER_PROFILE_FIELD_NOT_FOUND");
        }

        UserProfileFieldAlias? entity = await _dbContext.UserProfileFieldAliases
            .FirstOrDefaultAsync(
                item => item.ModuleName == normalizedModuleName && item.AliasCode == normalizedAliasCode && !item.IsDeleted,
                cancellationToken);
        DateTime utcNow = _timeProvider.UtcNow;
        if (entity == null)
        {
            entity = new UserProfileFieldAlias
            {
                ModuleName = normalizedModuleName,
                AliasCode = normalizedAliasCode,
                FieldCode = normalizedFieldCode,
                IsEnabled = command.IsEnabled,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _aliasRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity.FieldCode = normalizedFieldCode;
            entity.IsEnabled = command.IsEnabled;
            entity.UpdatedAt = utcNow;
            entity.UpdatedBy = "system";
            await _aliasRepository.UpdateAsync(entity, cancellationToken);
        }

        UserProfileFieldAliasSummary summary = new(entity.ModuleName, entity.AliasCode, entity.FieldCode, entity.IsEnabled);
        return Result<UserProfileFieldAliasSummary>.Success(summary);
    }
}
