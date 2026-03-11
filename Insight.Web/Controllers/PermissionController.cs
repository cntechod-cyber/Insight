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
/// <summary>
/// 类型定义。
/// </summary>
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
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GrantAsync( [FromBody] GrantRolePermissionRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<GrantRolePermissionCommand, RolePermissionSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<RolePermissionSummary>(
            result,
            "grant permission failed");
    }

    /// <summary>
    /// 撤销角色权限。
    /// </summary>
    /// <param name="request">撤销角色权限请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>撤销结果。</returns>
    [HttpPost("revoke")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> RevokeAsync( [FromBody] RevokeRolePermissionRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<RevokeRolePermissionCommand, RolePermissionSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<RolePermissionSummary>(
            result,
            "revoke permission failed");
    }

    [HttpPost("resources")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UpsertResourceAsync( [FromBody] UpsertPermissionResourceRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<UpsertPermissionResourceCommand, PermissionResourceSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<PermissionResourceSummary>(
            result,
            "upsert permission resource failed");
    }

    /// <summary>
    /// 批量授予角色权限。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <param name="request">批量授予角色权限请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授予结果。</returns>
    [HttpPost("roles/{roleName}/batch")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> BatchGrantAsync( [FromRoute] string roleName, [FromBody] BatchGrantRolePermissionsRequest? request, CancellationToken cancellationToken)
    {
        if (request == null)
        {
            return this.BadRequestApiResponse("request body is required", "REQUEST_BODY_REQUIRED");
        }

        BatchGrantRolePermissionsCommand command = request.ToCommand(roleName);
        object result = await _commandBus.SendAsync<BatchGrantRolePermissionsCommand, RolePermissionSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RolePermissionSummary>(
            result,
            "batch grant permission failed");
    }

    /// <summary>
    /// 刷新用户权限。
    /// </summary>
    /// <param name="request">刷新用户权限请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>刷新结果。</returns>
    [HttpPost("refresh")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> RefreshAsync( [FromBody] RefreshUserPermissionsRequest request, CancellationToken cancellationToken)
    {
        object result = await _commandBus.SendAsync<RefreshUserPermissionsCommand, UserEffectivePermissionSummary>(
            request.ToCommand(),
            cancellationToken);
        return this.ToCommandActionResult<UserEffectivePermissionSummary>(
            result,
            "refresh user permissions failed");
    }

    /// <summary>
    /// 查询权限目录。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限目录。</returns>
    [HttpGet("catalog")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetCatalogAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<PermissionDefinition>? catalog = await _queryBus.SendAsync<
            GetPermissionCatalogQuery,
            IReadOnlyList<PermissionDefinition>>(
            new GetPermissionCatalogQuery(),
            cancellationToken);
        return this.OkApiResponse(catalog);
    }

    /// <summary>
    /// 查询权限树。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限树。</returns>
    [HttpGet("tree")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetTreeAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<PermissionTreeNode>? tree = await _queryBus.SendAsync<
            GetPermissionTreeQuery,
            IReadOnlyList<PermissionTreeNode>>(
            new GetPermissionTreeQuery(),
            cancellationToken);
        return this.OkApiResponse(tree);
    }

    [HttpGet("roles/{roleName}/tree")]
    public async Task<IActionResult> GetRolePermissionTreeAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        IReadOnlyList<RolePermissionTreeNode>? tree = await _queryBus.SendAsync<
            GetRolePermissionTreeQuery,
            IReadOnlyList<RolePermissionTreeNode>>(
            roleName.ToGetRolePermissionTreeQuery(),
            cancellationToken);
        return this.OkApiResponse(tree);
    }

    /// <summary>
    /// 查询角色权限列表。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色权限摘要。</returns>
    [HttpGet("roles/{roleName}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetRolePermissionsAsync( [FromRoute] string roleName, CancellationToken cancellationToken)
    {
        RolePermissionSummary? summary = await _queryBus.SendAsync<
            GetRolePermissionsQuery,
            RolePermissionSummary>(
            roleName.ToGetRolePermissionsQuery(),
            cancellationToken);
        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 查询用户最终权限集合。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户最终权限摘要。</returns>
    [HttpGet("users/{userId}/effective")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetUserEffectivePermissionsAsync( [FromRoute] string userId, CancellationToken cancellationToken)
    {
        UserEffectivePermissionSummary? summary = await _queryBus.SendAsync<
            GetUserEffectivePermissionsQuery,
            UserEffectivePermissionSummary>(
            userId.ToGetUserEffectivePermissionsQuery(),
            cancellationToken);
        if (summary == null)
        {
            return this.NotFoundApiResponse("user not found", "USER_NOT_FOUND");
        }

        return this.OkApiResponse(summary);
    }
}
