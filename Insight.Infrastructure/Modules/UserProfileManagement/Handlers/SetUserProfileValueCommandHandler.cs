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
using System.Text.RegularExpressions;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Handlers;

/// <summary>
/// 设置用户扩展资料值命令处理器。
/// </summary>
public sealed class SetUserProfileValueCommandHandler : ICommandHandler<SetUserProfileValueCommand, UserProfileValueItem>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 用户扩展资料值仓储。
    /// </summary>
    private readonly IRepository<UserProfileValue, int> _valueRepository;

    /// <summary>
    /// 用户扩展资料值历史仓储。
    /// </summary>
    private readonly IRepository<UserProfileValueHistory, int> _historyRepository;

    /// <summary>
    /// 请求上下文访问器，用于获取当前用户信息。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化设置用户扩展资料值命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public SetUserProfileValueCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IRequestContextAccessor? requestContextAccessor = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        IUnitOfWork resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _valueRepository = resolvedUnitOfWork.GetRepository<UserProfileValue, int>();
        _historyRepository = resolvedUnitOfWork.GetRepository<UserProfileValueHistory, int>();
        _requestContextAccessor = requestContextAccessor;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理设置用户扩展资料值命令。
    /// </summary>
    /// <param name="command">命令参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>资料值结果。</returns>
    public async Task<IResult<UserProfileValueItem>> HandleAsync(SetUserProfileValueCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<UserProfileValueItem>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.ConsumerModuleName))
        {
            return Result<UserProfileValueItem>.Fail("业务模块名称不能为空。", "USER_PROFILE_MODULE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.FieldCode))
        {
            return Result<UserProfileValueItem>.Fail("字段编码不能为空。", "USER_PROFILE_FIELD_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.Value))
        {
            return Result<UserProfileValueItem>.Fail("字段值不能为空。", "USER_PROFILE_VALUE_REQUIRED");
        }

        string normalizedUserId = command.UserId.Trim();
        string normalizedModuleName = command.ConsumerModuleName.Trim();
        string requestedFieldCode = command.FieldCode.Trim();
        string normalizedValue = command.Value.Trim();
        string normalizedFieldCode = await UserProfileFieldCodeResolver.ResolveAsync(_dbContext, normalizedModuleName, requestedFieldCode, cancellationToken);

        IQueryable<UserAccount> userSource = _dbContext.UserAccounts
            .Where(item => item.UserId == normalizedUserId && !item.IsDeleted);
        userSource = await UserDataScopeResolver.ApplyUserScopeAsync(userSource, _dbContext, _requestContextAccessor, cancellationToken);
        bool userExists = await userSource.AnyAsync(cancellationToken);
        if (!userExists)
        {
            return Result<UserProfileValueItem>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        UserProfileFieldDefinition? definition = await _dbContext.UserProfileFieldDefinitions
            .FirstOrDefaultAsync(item => item.FieldCode == normalizedFieldCode && item.IsEnabled && !item.IsDeleted, cancellationToken);
        if (definition == null)
        {
            return Result<UserProfileValueItem>.Fail("字段定义不存在。", "USER_PROFILE_FIELD_NOT_FOUND");
        }

        if (definition.IsRequired && string.IsNullOrWhiteSpace(normalizedValue))
        {
            return Result<UserProfileValueItem>.Fail("字段值不能为空。", "USER_PROFILE_VALUE_REQUIRED");
        }

        if (definition.MaxLength.HasValue && normalizedValue.Length > definition.MaxLength.Value)
        {
            return Result<UserProfileValueItem>.Fail("字段值长度超出限制。", "USER_PROFILE_VALUE_TOO_LONG");
        }

        if (!string.IsNullOrWhiteSpace(definition.RegexPattern) && !Regex.IsMatch(normalizedValue, definition.RegexPattern))
        {
            return Result<UserProfileValueItem>.Fail("字段值格式不正确。", "USER_PROFILE_VALUE_FORMAT_INVALID");
        }

        IReadOnlyCollection<string> optionItems = DeserializeOptionItems(definition.OptionItemsSerialized);
        if (optionItems.Count > 0 && !optionItems.Contains(normalizedValue, StringComparer.OrdinalIgnoreCase))
        {
            return Result<UserProfileValueItem>.Fail("字段值不在允许选项中。", "USER_PROFILE_VALUE_OPTION_INVALID");
        }

        UserProfileFieldGrant? grant = await _dbContext.UserProfileFieldGrants
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.ModuleName == normalizedModuleName
                    && item.FieldCode == normalizedFieldCode
                    && item.CanWrite
                    && item.IsEnabled
                    && !item.IsDeleted,
                cancellationToken);
        if (grant == null)
        {
            return Result<UserProfileValueItem>.Fail("当前模块无权写入该字段。", "USER_PROFILE_FIELD_WRITE_FORBIDDEN");
        }

        UserProfileValue? entity = await _dbContext.UserProfileValues
            .FirstOrDefaultAsync(
                item => item.UserId == normalizedUserId
                    && item.FieldCode == normalizedFieldCode
                    && !item.IsDeleted,
                cancellationToken);
        DateTime utcNow = _timeProvider.UtcNow;
        if (entity == null)
        {
            entity = new UserProfileValue
            {
                UserId = normalizedUserId,
                FieldCode = normalizedFieldCode,
                Value = normalizedValue,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _valueRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            if (!string.Equals(entity.Value, normalizedValue, StringComparison.Ordinal))
            {
                int version = await ResolveNextVersionAsync(normalizedUserId, normalizedFieldCode, cancellationToken);
                await _historyRepository.AddAsync(new UserProfileValueHistory
                {
                    UserId = normalizedUserId,
                    FieldCode = normalizedFieldCode,
                    Value = entity.Value,
                    Version = version,
                    ChangeReason = "Update",
                    CreatedAt = utcNow,
                    CreatedBy = "system"
                }, cancellationToken);
            }

            entity.Value = normalizedValue;
            entity.UpdatedAt = utcNow;
            entity.UpdatedBy = "system";
            await _valueRepository.UpdateAsync(entity, cancellationToken);
        }

        UserProfileValueItem item = new(
            requestedFieldCode,
            definition.FieldCode,
            definition.DisplayName,
            normalizedValue,
            definition.IsSensitive,
            false,
            true,
            string.Equals(requestedFieldCode, definition.FieldCode, StringComparison.OrdinalIgnoreCase) ? "FieldCode" : "Alias");
        return Result<UserProfileValueItem>.Success(item);
    }

    /// <summary>
    /// 解析历史版本号。
    /// </summary>
    private async Task<int> ResolveNextVersionAsync(string userId, string fieldCode, CancellationToken cancellationToken)
    {
        int? lastVersion = await _dbContext.UserProfileValueHistories
            .AsNoTracking()
            .Where(item => item.UserId == userId && item.FieldCode == fieldCode && !item.IsDeleted)
            .MaxAsync(item => (int?)item.Version, cancellationToken);
        return (lastVersion ?? 0) + 1;
    }

    /// <summary>
    /// 反序列化选项集合。
    /// </summary>
    private static IReadOnlyCollection<string> DeserializeOptionItems(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return Array.Empty<string>();
        }

        return serialized
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
