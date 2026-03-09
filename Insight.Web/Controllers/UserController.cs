using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

/// <summary>
/// 用户管理 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/users")]
[Route("api/users")]
public class UserController : ControllerBase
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
    /// 初始化用户管理控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public UserController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 创建用户。
    /// </summary>
    /// <param name="request">创建用户请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        CreateUserCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<CreateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "create user failed");
    }

    [HttpPut("{userId}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] string userId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        UpdateUserCommand command = request.ToCommand(userId);
        object result = await _commandBus.SendAsync<UpdateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "update user failed");
    }

    [HttpPost("{userId}/disable")]
    public async Task<IActionResult> DisableAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        DisableUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<DisableUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "disable user failed");
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        DeleteUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<DeleteUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "delete user failed");
    }

    /// <summary>
    /// 根据用户标识查询用户信息。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetByUserIdAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        GetUserByUserIdQuery query = userId.ToGetUserByUserIdQuery();
        UserSummary? summary = await _queryBus.SendAsync<GetUserByUserIdQuery, UserSummary>(query, cancellationToken);
        if (summary == null)
        {
            return this.NotFoundApiResponse("user not found", "USER_NOT_FOUND");
        }

        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 查询用户列表。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用用户。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户列表。</returns>
    [HttpGet]
    public async Task<IActionResult> GetListAsync([FromQuery] bool activeOnly, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary>? users = await _queryBus.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
            activeOnly.ToGetUserListQuery(),
            cancellationToken);
        return this.OkApiResponse(users);
    }
}
