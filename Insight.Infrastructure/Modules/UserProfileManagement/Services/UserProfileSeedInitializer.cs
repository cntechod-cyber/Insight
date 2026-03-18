using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserProfileManagement.Models;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Services;

/// <summary>
/// 用户扩展资料默认种子初始化器。
/// </summary>
public sealed class UserProfileSeedInitializer
{
    /// <summary>
    /// 应用数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 字段定义仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldDefinition, int> _fieldDefinitionRepository;

    /// <summary>
    /// 字段授权仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldGrant, int> _fieldGrantRepository;

    /// <summary>
    /// 字段别名仓储。
    /// </summary>
    private readonly IRepository<UserProfileFieldAlias, int> _fieldAliasRepository;

    /// <summary>
    /// 工作单元。
    /// </summary>
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<UserProfileSeedInitializer> _logger;

    /// <summary>
    /// 初始化用户扩展资料默认种子初始化器实例。
    /// </summary>
    /// <param name="dbContext">应用数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志记录器。</param>
    public UserProfileSeedInitializer(AppDbContext dbContext, IUnitOfWork unitOfWork, ILogger<UserProfileSeedInitializer> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _fieldDefinitionRepository = _unitOfWork.GetRepository<UserProfileFieldDefinition, int>();
        _fieldGrantRepository = _unitOfWork.GetRepository<UserProfileFieldGrant, int>();
        _fieldAliasRepository = _unitOfWork.GetRepository<UserProfileFieldAlias, int>();
    }

    /// <summary>
    /// 执行用户扩展资料默认种子写入。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        DateTime utcNow = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        SeedFieldDefinition[] fieldDefinitions =
        [
            new("mobile_phone", "手机号", UserProfileFieldValueType.Text, true, true, 11, "^1\\d{10}$", Array.Empty<string>(), "Contact", 1, "用户手机号"),
            new("wechat_id", "微信号", UserProfileFieldValueType.Text, false, false, 64, "^[a-zA-Z0-9_-]+$", Array.Empty<string>(), "Contact", 2, "用户微信号"),
            new("qq_number", "QQ", UserProfileFieldValueType.Text, false, false, 20, "^\\d{5,20}$", Array.Empty<string>(), "Contact", 3, "用户 QQ 号"),
            new("contact_address", "联系地址", UserProfileFieldValueType.MultilineText, false, false, 256, null, Array.Empty<string>(), "Address", 1, "联系地址"),
            new("customer_level", "客户等级", UserProfileFieldValueType.Text, false, false, 16, null, ["A", "B", "C"], "Business", 1, "客户等级")
        ];
        SeedFieldGrant[] fieldGrants =
        [
            new("UserManagement", "mobile_phone", true, true),
            new("UserManagement", "wechat_id", true, true),
            new("UserManagement", "qq_number", true, true),
            new("UserManagement", "contact_address", true, true),
            new("UserManagement", "customer_level", true, true)
        ];
        SeedFieldAlias[] fieldAliases =
        [
            new("UserManagement", "phone_number", "mobile_phone")
        ];

        int fieldChangedCount = await SeedFieldDefinitionsAsync(fieldDefinitions, utcNow, cancellationToken);
        int grantChangedCount = await SeedFieldGrantsAsync(fieldGrants, utcNow, cancellationToken);
        int aliasChangedCount = await SeedFieldAliasesAsync(fieldAliases, utcNow, cancellationToken);

        if (fieldChangedCount > 0 || grantChangedCount > 0 || aliasChangedCount > 0)
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "用户扩展资料种子完成，字段变更 {FieldChangedCount} 条，授权变更 {GrantChangedCount} 条，别名变更 {AliasChangedCount} 条。",
            fieldChangedCount,
            grantChangedCount,
            aliasChangedCount);
    }

    /// <summary>
    /// 写入字段定义种子。
    /// </summary>
    /// <param name="definitions">字段定义种子集合。</param>
    /// <param name="utcNow">当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>变更数量。</returns>
    private async Task<int> SeedFieldDefinitionsAsync(
        IReadOnlyCollection<SeedFieldDefinition> definitions,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        string[] fieldCodes = definitions.Select(item => item.FieldCode).ToArray();
        Dictionary<string, UserProfileFieldDefinition> existing = await _dbContext.UserProfileFieldDefinitions
            .Where(item => fieldCodes.Contains(item.FieldCode))
            .ToDictionaryAsync(item => item.FieldCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
        int changedCount = 0;
        foreach (SeedFieldDefinition definition in definitions)
        {
            string? optionItemsSerialized = SerializeOptionItems(definition.OptionItems);
            if (!existing.TryGetValue(definition.FieldCode, out UserProfileFieldDefinition? entity))
            {
                await _fieldDefinitionRepository.AddAsync(new UserProfileFieldDefinition
                {
                    FieldCode = definition.FieldCode,
                    DisplayName = definition.DisplayName,
                    ValueType = definition.ValueType,
                    IsSensitive = definition.IsSensitive,
                    IsEnabled = true,
                    IsRequired = definition.IsRequired,
                    MaxLength = definition.MaxLength,
                    RegexPattern = definition.RegexPattern,
                    OptionItemsSerialized = optionItemsSerialized,
                    GroupName = definition.GroupName,
                    SortOrder = definition.SortOrder,
                    Description = definition.Description,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                changedCount++;
                continue;
            }

            bool changed = false;
            changed |= ApplyIfDifferent(entity.DisplayName, definition.DisplayName, value => entity.DisplayName = value);
            changed |= ApplyIfDifferent(entity.ValueType, definition.ValueType, value => entity.ValueType = value);
            changed |= ApplyIfDifferent(entity.IsSensitive, definition.IsSensitive, value => entity.IsSensitive = value);
            changed |= ApplyIfDifferent(entity.IsEnabled, true, value => entity.IsEnabled = value);
            changed |= ApplyIfDifferent(entity.IsRequired, definition.IsRequired, value => entity.IsRequired = value);
            changed |= ApplyIfDifferent(entity.MaxLength, definition.MaxLength, value => entity.MaxLength = value);
            changed |= ApplyIfDifferent(entity.RegexPattern, definition.RegexPattern, value => entity.RegexPattern = value);
            changed |= ApplyIfDifferent(entity.OptionItemsSerialized, optionItemsSerialized, value => entity.OptionItemsSerialized = value);
            changed |= ApplyIfDifferent(entity.GroupName, definition.GroupName, value => entity.GroupName = value);
            changed |= ApplyIfDifferent(entity.SortOrder, definition.SortOrder, value => entity.SortOrder = value);
            changed |= ApplyIfDifferent(entity.Description, definition.Description, value => entity.Description = value);
            if (entity.IsDeleted)
            {
                entity.IsDeleted = false;
                entity.DeletedAt = null;
                changed = true;
            }

            if (changed)
            {
                entity.UpdatedAt = utcNow;
                entity.UpdatedBy = "seed";
                changedCount++;
            }
        }

        return changedCount;
    }

    /// <summary>
    /// 写入字段授权种子。
    /// </summary>
    /// <param name="grants">字段授权种子集合。</param>
    /// <param name="utcNow">当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>变更数量。</returns>
    private async Task<int> SeedFieldGrantsAsync(
        IReadOnlyCollection<SeedFieldGrant> grants,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        string[] moduleNames = grants.Select(item => item.ModuleName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        string[] fieldCodes = grants.Select(item => item.FieldCode).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        List<UserProfileFieldGrant> existing = await _dbContext.UserProfileFieldGrants
            .Where(item => moduleNames.Contains(item.ModuleName) && fieldCodes.Contains(item.FieldCode))
            .ToListAsync(cancellationToken);
        int changedCount = 0;
        foreach (SeedFieldGrant grant in grants)
        {
            UserProfileFieldGrant? entity = existing.FirstOrDefault(item =>
                string.Equals(item.ModuleName, grant.ModuleName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.FieldCode, grant.FieldCode, StringComparison.OrdinalIgnoreCase));
            if (entity == null)
            {
                await _fieldGrantRepository.AddAsync(new UserProfileFieldGrant
                {
                    ModuleName = grant.ModuleName,
                    FieldCode = grant.FieldCode,
                    CanRead = grant.CanRead,
                    CanWrite = grant.CanWrite,
                    IsEnabled = true,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                changedCount++;
                continue;
            }

            bool changed = false;
            changed |= ApplyIfDifferent(entity.CanRead, grant.CanRead, value => entity.CanRead = value);
            changed |= ApplyIfDifferent(entity.CanWrite, grant.CanWrite, value => entity.CanWrite = value);
            changed |= ApplyIfDifferent(entity.IsEnabled, true, value => entity.IsEnabled = value);
            if (entity.IsDeleted)
            {
                entity.IsDeleted = false;
                entity.DeletedAt = null;
                changed = true;
            }

            if (changed)
            {
                entity.UpdatedAt = utcNow;
                entity.UpdatedBy = "seed";
                changedCount++;
            }
        }

        return changedCount;
    }

    /// <summary>
    /// 写入字段别名种子。
    /// </summary>
    /// <param name="aliases">字段别名种子集合。</param>
    /// <param name="utcNow">当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>变更数量。</returns>
    private async Task<int> SeedFieldAliasesAsync(
        IReadOnlyCollection<SeedFieldAlias> aliases,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        string[] moduleNames = aliases.Select(item => item.ModuleName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        List<UserProfileFieldAlias> existing = await _dbContext.UserProfileFieldAliases
            .Where(item => moduleNames.Contains(item.ModuleName))
            .ToListAsync(cancellationToken);
        int changedCount = 0;
        foreach (SeedFieldAlias alias in aliases)
        {
            UserProfileFieldAlias? entity = existing.FirstOrDefault(item =>
                string.Equals(item.ModuleName, alias.ModuleName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.AliasCode, alias.AliasCode, StringComparison.OrdinalIgnoreCase));
            if (entity == null)
            {
                await _fieldAliasRepository.AddAsync(new UserProfileFieldAlias
                {
                    ModuleName = alias.ModuleName,
                    AliasCode = alias.AliasCode,
                    FieldCode = alias.FieldCode,
                    IsEnabled = true,
                    CreatedAt = utcNow,
                    CreatedBy = "seed"
                }, cancellationToken);
                changedCount++;
                continue;
            }

            bool changed = false;
            changed |= ApplyIfDifferent(entity.FieldCode, alias.FieldCode, value => entity.FieldCode = value);
            changed |= ApplyIfDifferent(entity.IsEnabled, true, value => entity.IsEnabled = value);
            if (entity.IsDeleted)
            {
                entity.IsDeleted = false;
                entity.DeletedAt = null;
                changed = true;
            }

            if (changed)
            {
                entity.UpdatedAt = utcNow;
                entity.UpdatedBy = "seed";
                changedCount++;
            }
        }

        return changedCount;
    }

    /// <summary>
    /// 将选项集合序列化为字符串。
    /// </summary>
    /// <param name="optionItems">选项集合。</param>
    /// <returns>序列化结果。</returns>
    private static string? SerializeOptionItems(IReadOnlyCollection<string> optionItems)
    {
        string[] normalized = optionItems
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return normalized.Length == 0 ? null : string.Join('\n', normalized);
    }

    /// <summary>
    /// 在值变化时应用赋值。
    /// </summary>
    /// <typeparam name="T">值类型。</typeparam>
    /// <param name="currentValue">当前值。</param>
    /// <param name="newValue">新值。</param>
    /// <param name="setter">赋值委托。</param>
    /// <returns>是否发生变化。</returns>
    private static bool ApplyIfDifferent<T>(T currentValue, T newValue, Action<T> setter)
    {
        if (EqualityComparer<T>.Default.Equals(currentValue, newValue))
        {
            return false;
        }

        setter(newValue);
        return true;
    }
}
