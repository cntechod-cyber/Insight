using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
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
/// 新增或更新用户扩展资料字段定义命令处理器。
/// </summary>
public sealed class UpsertUserProfileFieldDefinitionCommandHandler : ICommandHandler<UpsertUserProfileFieldDefinitionCommand, UserProfileFieldDefinitionSummary>
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 字段定义仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldDefinition, int> _definitionRepository;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化新增或更新用户扩展资料字段定义命令处理器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public UpsertUserProfileFieldDefinitionCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _definitionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserProfileFieldDefinition, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理新增或更新字段定义命令。
    /// </summary>
    /// <param name="command">命令参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>字段定义摘要结果。</returns>
    public async Task<IResult<UserProfileFieldDefinitionSummary>> HandleAsync(UpsertUserProfileFieldDefinitionCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.FieldCode))
        {
            return Result<UserProfileFieldDefinitionSummary>.Fail("字段编码不能为空。", "USER_PROFILE_FIELD_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result<UserProfileFieldDefinitionSummary>.Fail("字段显示名称不能为空。", "USER_PROFILE_FIELD_NAME_REQUIRED");
        }

        if (!Enum.TryParse(command.ValueType.Trim(), true, out UserProfileFieldValueType valueType))
        {
            return Result<UserProfileFieldDefinitionSummary>.Fail("字段值类型无效。", "USER_PROFILE_FIELD_TYPE_INVALID");
        }

        if (command.MaxLength.HasValue && command.MaxLength.Value <= 0)
        {
            return Result<UserProfileFieldDefinitionSummary>.Fail("最大长度必须大于零。", "USER_PROFILE_FIELD_MAX_LENGTH_INVALID");
        }

        string? regexPattern = string.IsNullOrWhiteSpace(command.RegexPattern) ? null : command.RegexPattern.Trim();
        if (regexPattern != null)
        {
            try
            {
                _ = Regex.IsMatch(string.Empty, regexPattern);
            }
            catch (ArgumentException)
            {
                return Result<UserProfileFieldDefinitionSummary>.Fail("正则表达式无效。", "USER_PROFILE_FIELD_REGEX_INVALID");
            }
        }

        IReadOnlyCollection<string> optionItems = command.OptionItems
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string? optionItemsSerialized = optionItems.Count == 0 ? null : string.Join('\n', optionItems);

        string normalizedFieldCode = command.FieldCode.Trim();
        string normalizedDisplayName = command.DisplayName.Trim();
        UserProfileFieldDefinition? entity = await _dbContext.UserProfileFieldDefinitions
            .FirstOrDefaultAsync(item => item.FieldCode == normalizedFieldCode && !item.IsDeleted, cancellationToken);
        DateTime utcNow = _timeProvider.UtcNow;
        if (entity == null)
        {
            entity = new UserProfileFieldDefinition
            {
                FieldCode = normalizedFieldCode,
                DisplayName = normalizedDisplayName,
                ValueType = valueType,
                IsSensitive = command.IsSensitive,
                IsEnabled = command.IsEnabled,
                IsRequired = command.IsRequired,
                MaxLength = command.MaxLength,
                RegexPattern = regexPattern,
                OptionItemsSerialized = optionItemsSerialized,
                GroupName = string.IsNullOrWhiteSpace(command.GroupName) ? null : command.GroupName.Trim(),
                SortOrder = command.SortOrder,
                Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _definitionRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity.DisplayName = normalizedDisplayName;
            entity.ValueType = valueType;
            entity.IsSensitive = command.IsSensitive;
            entity.IsEnabled = command.IsEnabled;
            entity.IsRequired = command.IsRequired;
            entity.MaxLength = command.MaxLength;
            entity.RegexPattern = regexPattern;
            entity.OptionItemsSerialized = optionItemsSerialized;
            entity.GroupName = string.IsNullOrWhiteSpace(command.GroupName) ? null : command.GroupName.Trim();
            entity.SortOrder = command.SortOrder;
            entity.Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();
            entity.UpdatedAt = utcNow;
            entity.UpdatedBy = "system";
            await _definitionRepository.UpdateAsync(entity, cancellationToken);
        }

        UserProfileFieldDefinitionSummary summary = new(
            entity.FieldCode,
            entity.DisplayName,
            entity.ValueType.ToString(),
            entity.IsSensitive,
            entity.IsEnabled,
            entity.IsRequired,
            entity.MaxLength,
            entity.RegexPattern,
            DeserializeOptionItems(entity.OptionItemsSerialized),
            entity.GroupName,
            entity.SortOrder,
            entity.Description);
        return Result<UserProfileFieldDefinitionSummary>.Success(summary);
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
