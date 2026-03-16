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
/// 权限树查询处理器。
/// </summary>
public sealed class GetPermissionTreeQueryHandler :
    IQueryHandler<GetPermissionTreeQuery, IReadOnlyList<PermissionTreeNode>>
{
    /// <summary>
    /// 模块权限注册表。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;
    /// <summary>
    /// 数据库上下文，用于读取权限资源。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化权限树查询处理器实例。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public GetPermissionTreeQueryHandler(AppDbContext dbContext, IModulePermissionRegistry modulePermissionRegistry)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _modulePermissionRegistry = modulePermissionRegistry ??
            throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 处理权限树查询并返回树结构数据。
    /// </summary>
    /// <param name="query">权限树查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限树查询结果。</returns>
    public async Task<IResult<IReadOnlyList<PermissionTreeNode>>> HandleAsync(GetPermissionTreeQuery query, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PermissionTreeNode> resourceTree = await BuildResourceTreeAsync(cancellationToken);
        if (resourceTree.Count > 0)
        {
            return Result<IReadOnlyList<PermissionTreeNode>>.Success(resourceTree);
        }

        IReadOnlyCollection<PermissionDefinition> permissions = _modulePermissionRegistry.GetAll();
        IReadOnlyList<PermissionTreeNode> tree = permissions
            .GroupBy(
                item => item.Module ?? string.Empty,
                StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => new PermissionTreeNode(
                $"module:{group.Key}",
                group.Key,
                group.Key,
                PermissionResourceType.Menu,
                group
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(item => new PermissionTreeNode(
                        $"permission:{item.Name}",
                        item.Name,
                        item.Description,
                        PermissionResourceType.Api,
                        Array.Empty<PermissionTreeNode>()))
                    .ToArray()))
            .ToArray();
        return Result<IReadOnlyList<PermissionTreeNode>>.Success(tree);
    }

    private async Task<IReadOnlyList<PermissionTreeNode>> BuildResourceTreeAsync(CancellationToken cancellationToken)
    {
        List<PermissionResource> resources = await _dbContext.PermissionResources
            .AsNoTracking()
            .Where(item => !item.IsDeleted)
            .OrderBy(item => item.ResourceType)
            .ThenBy(item => item.Module)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);
        if (resources.Count == 0)
        {
            return Array.Empty<PermissionTreeNode>();
        }

        Dictionary<int, List<PermissionResource>> childrenByParentId = resources
            .Where(item => item.ParentId.HasValue)
            .GroupBy(item => item.ParentId!.Value)
            .ToDictionary(group => group.Key, group => group.ToList());
        List<PermissionTreeNode> roots = resources
            .Where(item => !item.ParentId.HasValue)
            .OrderBy(item => item.Module, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(item => ToTreeNode(item, childrenByParentId))
            .ToList();
        return roots;
    }

    private static PermissionTreeNode ToTreeNode(PermissionResource resource, IReadOnlyDictionary<int, List<PermissionResource>> childrenByParentId)
    {
        PermissionTreeNode[] children = childrenByParentId.TryGetValue(resource.Id, out List<PermissionResource>? childrenResources)
            ? childrenResources
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => ToTreeNode(item, childrenByParentId))
                .ToArray()
            : Array.Empty<PermissionTreeNode>();
        return new PermissionTreeNode(
            resource.ResourceKey,
            resource.Name,
            resource.DisplayName,
            (PermissionResourceType)resource.ResourceType,
            children);
    }
}



