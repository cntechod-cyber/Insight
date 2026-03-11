using Insight.Application.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

/// <summary>
/// 角色管理控制器，提供角色的增删改查接口。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/roles")]
[Route("api/roles")]
/// <summary>
/// 类型定义。
/// </summary>
public sealed class RoleController : ControllerBase
{
    /// <summary>
    /// 命令总线，用于分发写操作请求。
    /// </summary>
    private readonly ICommandBus _commandBus;
    /// <summary>
    /// 查询总线，用于分发读操作请求。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 初始化角色管理控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public RoleController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 创建角色。
    /// </summary>
    /// <param name="request">创建角色请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    [HttpPost]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> CreateAsync( [FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        CreateRoleCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<CreateRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "create role failed");
    }

    /// <summary>
    /// 更新指定角色信息。
    /// </summary>
    /// <param name="roleName">目标角色名称。</param>
    /// <param name="request">更新角色请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
    [HttpPut("{roleName}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UpdateAsync( [FromRoute] string roleName, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        UpdateRoleCommand command = request.ToCommand(roleName);
        object result = await _commandBus.SendAsync<UpdateRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "update role failed");
    }

    /// <summary>
    /// 获取角色列表。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用角色。</param>
    /// <param name="name">角色名称筛选。</param>
    /// <param name="status">角色状态筛选。</param>
    /// <param name="dataScope">数据范围筛选（Self/Department/All）。</param>
    /// <param name="createdFrom">创建时间起始筛选。</param>
    /// <param name="createdTo">创建时间结束筛选。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="keyword">关键字搜索（名称/描述）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色列表。</returns>
    [HttpGet]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetListAsync( [FromQuery] bool activeOnly, [FromQuery] string? name, [FromQuery] string? status, [FromQuery] string? dataScope, [FromQuery] DateTime? createdFrom, [FromQuery] DateTime? createdTo, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? keyword = null, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<RoleSummary>? roles = await _queryBus.SendAsync<
            GetRoleListQuery,
            IPaginatedResult<RoleSummary>>(
            activeOnly.ToGetRoleListQuery(name, status, dataScope, createdFrom, createdTo, page, pageSize, keyword),
            cancellationToken);
        return this.OkApiResponse(roles);
    }

    /// <summary>
    /// 按角色名称查询用户列表。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色下用户分页列表。</returns>
    [HttpGet("{roleName}/users")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetRoleUsersAsync( [FromRoute] string roleName, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<RoleUserSummary>? users = await _queryBus.SendAsync<
            GetRoleUsersQuery,
            IPaginatedResult<RoleUserSummary>>(
            roleName.ToGetRoleUsersQuery(page, pageSize),
            cancellationToken);
        return this.OkApiResponse(users);
    }

    /// <summary>
    /// 启用指定角色。
    /// </summary>
    /// <param name="roleName">目标角色名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>启用结果。</returns>
    [HttpPost("{roleName}/enable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> EnableAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        EnableRoleCommand command = new()
        {
            RoleName = roleName
        };
        object result = await _commandBus.SendAsync<EnableRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "enable role failed");
    }

    /// <summary>
    /// 禁用指定角色。
    /// </summary>
    /// <param name="roleName">目标角色名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用结果。</returns>
    [HttpPost("{roleName}/disable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> DisableAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        DisableRoleCommand command = new()
        {
            RoleName = roleName
        };
        object result = await _commandBus.SendAsync<DisableRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "disable role failed");
    }

    /// <summary>
    /// 复制指定角色。
    /// </summary>
    /// <param name="roleName">源角色名称。</param>
    /// <param name="request">复制角色请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>复制结果。</returns>
    [HttpPost("{roleName}/copy")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> CopyAsync( [FromRoute] string roleName, [FromBody] CopyRoleRequest request, CancellationToken cancellationToken)
    {
        CopyRoleCommand command = request.ToCommand(roleName);
        object result = await _commandBus.SendAsync<CopyRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "copy role failed");
    }

    /// <summary>
    /// 删除指定角色。
    /// </summary>
    /// <param name="roleName">目标角色名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    [HttpDelete("{roleName}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> DeleteAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        DeleteRoleCommand command = new()
        {
            RoleName = roleName
        };
        object result = await _commandBus.SendAsync<DeleteRoleCommand, RoleSummary>(
            command,
            cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "delete role failed");
    }
}
