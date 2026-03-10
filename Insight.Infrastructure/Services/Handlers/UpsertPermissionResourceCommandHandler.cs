using Insight.Application.Interfaces;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class UpsertPermissionResourceCommandHandler : ICommandHandler<UpsertPermissionResourceCommand, PermissionResourceSummary>
{
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly IRepository<PermissionResource, int> _resourceRepository;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public UpsertPermissionResourceCommandHandler( AppDbContext dbContext, IUnitOfWork unitOfWork, IModulePermissionRegistry modulePermissionRegistry)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _resourceRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<PermissionResource, int>();
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IResult<PermissionResourceSummary>> HandleAsync( UpsertPermissionResourceCommand command, CancellationToken cancellationToken = default)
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
            DateTime utcNow = DateTime.UtcNow;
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
            entity.UpdatedAt = DateTime.UtcNow;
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
