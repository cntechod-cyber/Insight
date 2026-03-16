using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 角色权限树查询处理器。
/// </summary>
public sealed class GetRolePermissionTreeQueryHandler :
    IQueryHandler<GetRolePermissionTreeQuery, IReadOnlyList<RolePermissionTreeNode>>
{
    /// <summary>
    /// 模块权限注册表，用于读取权限目录。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;
    /// <summary>
    /// 数据库上下文，用于读取权限资源与绑定信息。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化角色权限树查询处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public GetRolePermissionTreeQueryHandler(AppDbContext dbContext, IModulePermissionRegistry modulePermissionRegistry)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 处理角色权限树查询并返回权限树节点列表。
    /// </summary>
    /// <param name="query">角色权限树查询条件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限树结果。</returns>
    public async Task<IResult<IReadOnlyList<RolePermissionTreeNode>>> HandleAsync(GetRolePermissionTreeQuery query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.RoleName))
        {
            return Result<IReadOnlyList<RolePermissionTreeNode>>.Fail("角色名称不能为空。", "ROLE_NAME_REQUIRED");
        }

        string roleName = query.RoleName.Trim();
        string[] selectedPermissions = await _dbContext.RolePermissionBindings
            .AsNoTracking()
            .Where(item => item.RoleName == roleName)
            .GroupJoin(
                _dbContext.PermissionResources.AsNoTracking(),
                binding => binding.ResourceId,
                resource => (int?)resource.Id,
                (binding, resources) => new
                {
                    binding.PermissionName,
                    ResourcePermissionName = resources
                        .Select(item => item.PermissionName)
                        .FirstOrDefault()
                })
            .Select(item => string.IsNullOrWhiteSpace(item.ResourcePermissionName)
                ? item.PermissionName
                : item.ResourcePermissionName!)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        HashSet<string> selectedPermissionSet = selectedPermissions
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        List<PermissionResource> resources = await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item => !item.IsDeleted)
            .OrderBy(item => item.ResourceType)
            .ThenBy(item => item.Module)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);
        if (resources.Count > 0)
        {
            Dictionary<int, List<PermissionResource>> childrenByParentId = resources
                .Where(item => item.ParentId.HasValue)
                .GroupBy(item => item.ParentId!.Value)
                .ToDictionary(group => group.Key, group => group.ToList());
            IReadOnlyList<RolePermissionTreeNode> roots = resources
                .Where(item => !item.ParentId.HasValue)
                .OrderBy(item => item.Module, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => BuildRoleTreeNode(item, childrenByParentId, selectedPermissionSet).Node)
                .ToArray();
            return Result<IReadOnlyList<RolePermissionTreeNode>>.Success(roots);
        }

        IReadOnlyCollection<PermissionDefinition> permissions = _modulePermissionRegistry.GetAll();
        IReadOnlyList<RolePermissionTreeNode> fallbackTree = permissions
            .GroupBy(item => item.Module ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                RolePermissionTreeNode[] children = group
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(item =>
                    {
                        bool selected = selectedPermissionSet.Contains(item.Name);
                        return new RolePermissionTreeNode(
                            $"permission:{item.Name}",
                            item.Name,
                            item.Description,
                            PermissionResourceType.Api,
                            selected,
                            false,
                            Array.Empty<RolePermissionTreeNode>());
                    })
                    .ToArray();
                bool allSelected = children.Length > 0 && children.All(item => item.Selected);
                bool anySelected = children.Any(item => item.Selected);
                return new RolePermissionTreeNode(
                    $"module:{group.Key}",
                    group.Key,
                    group.Key,
                    PermissionResourceType.Menu,
                    allSelected,
                    anySelected && !allSelected,
                    children);
            })
            .ToArray();
        return Result<IReadOnlyList<RolePermissionTreeNode>>.Success(fallbackTree);
    }

    private static (RolePermissionTreeNode Node, bool AnySelected, bool AllSelected) BuildRoleTreeNode(
        PermissionResource resource,
        IReadOnlyDictionary<int, List<PermissionResource>> childrenByParentId,
        IReadOnlySet<string> selectedPermissionSet)
    {
        (RolePermissionTreeNode Node, bool AnySelected, bool AllSelected)[] childResults = childrenByParentId.TryGetValue(resource.Id, out List<PermissionResource>? childrenResources)
            ? childrenResources
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => BuildRoleTreeNode(item, childrenByParentId, selectedPermissionSet))
                .ToArray()
            : Array.Empty<(RolePermissionTreeNode Node, bool AnySelected, bool AllSelected)>();

        bool hasOwnPermission = !string.IsNullOrWhiteSpace(resource.PermissionName);
        bool ownSelected = hasOwnPermission && selectedPermissionSet.Contains(resource.PermissionName!);
        bool anyChildSelected = childResults.Any(item => item.AnySelected);
        bool allChildrenSelected = childResults.Length > 0 && childResults.All(item => item.AllSelected);

        bool anySelected = ownSelected || anyChildSelected;
        bool allSelected;
        if (childResults.Length == 0)
        {
            allSelected = ownSelected;
        }
        else
        {
            allSelected = allChildrenSelected && (!hasOwnPermission || ownSelected);
        }

        RolePermissionTreeNode node = new(
            resource.ResourceKey,
            resource.Name,
            resource.DisplayName,
            (PermissionResourceType)resource.ResourceType,
            allSelected,
            anySelected && !allSelected,
            childResults.Select(item => item.Node).ToArray());
        return (node, anySelected, allSelected);
    }
}



