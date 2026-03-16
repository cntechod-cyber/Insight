using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 新增或更新权限资源命令处理器。
/// </summary>
public sealed class UpsertPermissionResourceCommandHandler : ICommandHandler<UpsertPermissionResourceCommand, PermissionResourceSummary>
{
    /// <summary>
    /// 数据库上下文，用于读取权限资源。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 权限资源仓储。
    /// </summary>
    private readonly IRepository<PermissionResource, int> _resourceRepository;
    /// <summary>
    /// 模块权限注册表。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化权限资源命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public UpsertPermissionResourceCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _resourceRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<PermissionResource, int>();
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理权限资源新增或更新命令。
    /// </summary>
    /// <param name="command">权限资源命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限资源摘要结果。</returns>
    public async Task<IResult<PermissionResourceSummary>> HandleAsync(UpsertPermissionResourceCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ResourceKey))
        {
            return Result<PermissionResourceSummary>.Fail("资源键不能为空。", "RESOURCE_KEY_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.Name))
        {
            return Result<PermissionResourceSummary>.Fail("资源名称不能为空。", "RESOURCE_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result<PermissionResourceSummary>.Fail("资源显示名称不能为空。", "RESOURCE_DISPLAY_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(command.Module))
        {
            return Result<PermissionResourceSummary>.Fail("模块名称不能为空。", "MODULE_REQUIRED");
        }

        if (!Enum.IsDefined(typeof(PermissionResourceType), command.ResourceType))
        {
            return Result<PermissionResourceSummary>.Fail("资源类型不支持。", "RESOURCE_TYPE_NOT_SUPPORTED");
        }

        if (command.ResourceType != PermissionResourceType.Menu && string.IsNullOrWhiteSpace(command.PermissionName))
        {
            return Result<PermissionResourceSummary>.Fail("权限名称不能为空。", "PERMISSION_NAME_REQUIRED");
        }

        string normalizedResourceKey = command.ResourceKey.Trim();
        string normalizedName = command.Name.Trim();
        string normalizedDisplayName = command.DisplayName.Trim();
        string normalizedModule = command.Module.Trim();
        string? normalizedPermissionName = string.IsNullOrWhiteSpace(command.PermissionName)
            ? null
            : command.PermissionName.Trim();
        string? normalizedParentKey = string.IsNullOrWhiteSpace(command.ParentResourceKey)
            ? null
            : command.ParentResourceKey.Trim();

        if (!string.IsNullOrWhiteSpace(normalizedPermissionName))
        {
            bool permissionExists = _modulePermissionRegistry
                .GetAll()
                .Any(p => string.Equals(p.Name, normalizedPermissionName, StringComparison.OrdinalIgnoreCase));
            if (!permissionExists)
            {
                return Result<PermissionResourceSummary>.Fail("权限不存在。", "PERMISSION_NOT_FOUND");
            }
        }

        if (string.Equals(normalizedResourceKey, normalizedParentKey, StringComparison.OrdinalIgnoreCase))
        {
            return Result<PermissionResourceSummary>.Fail("父级资源非法。", "PARENT_RESOURCE_INVALID");
        }

        PermissionResource? parentResource = null;
        if (!string.IsNullOrWhiteSpace(normalizedParentKey))
        {
            parentResource = await _dbContext.PermissionResources.FirstOrDefaultAsync(
                item => item.ResourceKey == normalizedParentKey && !item.IsDeleted,
                cancellationToken);
            if (parentResource == null)
            {
                return Result<PermissionResourceSummary>.Fail("父级资源不存在。", "PARENT_RESOURCE_NOT_FOUND");
            }
        }

        PermissionResource? entity = await _dbContext.PermissionResources.FirstOrDefaultAsync(
            item => item.ResourceKey == normalizedResourceKey && !item.IsDeleted,
            cancellationToken);
        if (entity == null)
        {
            DateTime utcNow = _timeProvider.UtcNow;
            entity = new PermissionResource
            {
                ResourceKey = normalizedResourceKey,
                Name = normalizedName,
                DisplayName = normalizedDisplayName,
                ResourceType = (int)command.ResourceType,
                Module = normalizedModule,
                PermissionName = normalizedPermissionName,
                ParentId = parentResource?.Id,
                CreatedAt = utcNow,
                CreatedBy = "system"
            };
            await _resourceRepository.AddAsync(entity, cancellationToken);
        }
        else
        {
            entity.Name = normalizedName;
            entity.DisplayName = normalizedDisplayName;
            entity.ResourceType = (int)command.ResourceType;
            entity.Module = normalizedModule;
            entity.PermissionName = normalizedPermissionName;
            entity.ParentId = parentResource?.Id;
            entity.UpdatedAt = _timeProvider.UtcNow;
            entity.UpdatedBy = "system";
            await _resourceRepository.UpdateAsync(entity, cancellationToken);
        }

        PermissionResourceSummary summary = new(
            entity.ResourceKey,
            entity.Name,
            entity.DisplayName,
            (PermissionResourceType)entity.ResourceType,
            entity.Module,
            entity.PermissionName,
            parentResource?.ResourceKey,
            entity.CreatedAt);
        return Result<PermissionResourceSummary>.Success(summary);
    }
}



