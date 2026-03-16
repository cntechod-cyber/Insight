using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Infrastructure.Modules.PermissionManagement.Handlers;

/// <summary>
/// 权限目录查询处理器。
/// </summary>
public sealed class GetPermissionCatalogQueryHandler : IQueryHandler<GetPermissionCatalogQuery, IReadOnlyList<PermissionDefinition>>
{
    /// <summary>
    /// 模块权限注册表。
    /// </summary>
    private readonly IModulePermissionRegistry _modulePermissionRegistry;

    /// <summary>
    /// 初始化权限目录查询处理器实例。
    /// </summary>
    /// <param name="modulePermissionRegistry">模块权限注册表。</param>
    public GetPermissionCatalogQueryHandler(IModulePermissionRegistry modulePermissionRegistry)
    {
        _modulePermissionRegistry = modulePermissionRegistry ?? throw new ArgumentNullException(nameof(modulePermissionRegistry));
    }

    /// <summary>
    /// 处理权限目录查询并返回权限定义列表。
    /// </summary>
    /// <param name="query">权限目录查询参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    public Task<IResult<IReadOnlyList<PermissionDefinition>>> HandleAsync(GetPermissionCatalogQuery query, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PermissionDefinition> permissions = _modulePermissionRegistry
            .GetAll()
            .OrderBy(item => item.Module, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return Task.FromResult<IResult<IReadOnlyList<PermissionDefinition>>>(Result<IReadOnlyList<PermissionDefinition>>.Success(permissions));
    }
}



