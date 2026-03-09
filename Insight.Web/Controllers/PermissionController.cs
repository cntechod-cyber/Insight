using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

/// <summary>
/// 权限管理 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/permissions")]
[Route("api/permissions")]
public sealed class PermissionController : ControllerBase
{
    /// <summary>
    /// 命令总线。
    /// </summary>
    private readonly ICommandBus _commandBus;

    /// <summary>
    /// 查询总线。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 初始化权限管理控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public PermissionController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 授予角色权限。
    /// </summary>
    /// <param name="request">授予角色权限请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授予结果。</returns>
    [HttpPost("grant")]
    public async Task<IActionResult> GrantAsync([FromBody] GrantRolePermissionRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<GrantRolePermissionCommand, RolePermissionSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<RolePermissionSummary>(result, "grant permission failed");
    }

    [HttpPost("revoke")]
    public async Task<IActionResult> RevokeAsync([FromBody] RevokeRolePermissionRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<RevokeRolePermissionCommand, RolePermissionSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<RolePermissionSummary>(result, "revoke permission failed");
    }

    /// <summary>
    /// 查询权限目录。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限目录。</returns>
    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalogAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<PermissionDefinition>? catalog = await _queryBus.SendAsync<GetPermissionCatalogQuery, IReadOnlyList<PermissionDefinition>>(
            new GetPermissionCatalogQuery(),
            cancellationToken);
        return this.OkApiResponse(catalog);
    }

    /// <summary>
    /// 查询角色权限列表。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限摘要。</returns>
    [HttpGet("roles/{roleName}")]
    public async Task<IActionResult> GetRolePermissionsAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        RolePermissionSummary? summary = await _queryBus.SendAsync<GetRolePermissionsQuery, RolePermissionSummary>(
            roleName.ToGetRolePermissionsQuery(),
            cancellationToken);
        return this.OkApiResponse(summary);
    }
}
