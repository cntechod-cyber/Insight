using Insight.Application.Interfaces;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Web.Extensions;
using Insight.Web.Models;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

/// <summary>
/// 用户管理 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/users")]
[Route("api/users")]
/// <summary>
/// 类型定义。
/// </summary>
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
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> CreateAsync([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        CreateUserCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<CreateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "create user failed");
    }

    [HttpPut("{userId}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UpdateAsync([FromRoute] string userId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        UpdateUserCommand command = request.ToCommand(userId);
        object result = await _commandBus.SendAsync<UpdateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "update user failed");
    }

    [HttpPost("{userId}/roles/unassign")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UnassignRoleAsync( [FromRoute] string userId, [FromBody] UnassignUserRoleRequest request, CancellationToken cancellationToken)
    {
        UnassignUserRoleCommand command = request.ToCommand(userId);
        object result = await _commandBus.SendAsync<UnassignUserRoleCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "unassign user role failed");
    }

    [HttpPost("{userId}/disable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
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
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> DeleteAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        DeleteUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<DeleteUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "delete user failed");
    }

    [HttpPost("batch/enable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> BatchEnableAsync([FromBody] BatchUserIdsRequest request, CancellationToken cancellationToken)
    {
        BatchEnableUsersCommand command = new()
        {
            UserIds = request.UserIds
        };
        object result = await _commandBus.SendAsync<BatchEnableUsersCommand, int>(command, cancellationToken);
        return this.ToCommandActionResult<int>(result, "batch enable users failed");
    }

    [HttpPost("batch/disable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> BatchDisableAsync([FromBody] BatchUserIdsRequest request, CancellationToken cancellationToken)
    {
        BatchDisableUsersCommand command = new()
        {
            UserIds = request.UserIds
        };
        object result = await _commandBus.SendAsync<BatchDisableUsersCommand, int>(command, cancellationToken);
        return this.ToCommandActionResult<int>(result, "batch disable users failed");
    }

    [HttpPost("import")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> ImportAsync([FromBody] ImportUsersRequest request, CancellationToken cancellationToken)
    {
        ImportUsersCommand command = new()
        {
            Users = request.Users.Select(item => new ImportUserItem(
                item.UserId,
                item.DisplayName,
                item.Email,
                item.Roles,
                item.PhoneNumber,
                item.AvatarUrl,
                item.DepartmentId,
                item.Password)).ToArray()
        };
        object result = await _commandBus.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(command, cancellationToken);
        return this.ToCommandActionResult<IReadOnlyCollection<UserSummary>>(result, "import users failed");
    }

    [HttpGet("export")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> ExportAsync( [FromQuery] bool activeOnly, [FromQuery] int? departmentId, [FromQuery] string? keyword, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary>? users = await _queryBus.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
            activeOnly.ToGetUserListQuery(departmentId, keyword),
            cancellationToken);
        string csv = BuildUserCsv(users ?? Array.Empty<UserSummary>());
        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] csvBytes = Encoding.UTF8.GetBytes(csv);
        byte[] content = new byte[preamble.Length + csvBytes.Length];
        Buffer.BlockCopy(preamble, 0, content, 0, preamble.Length);
        Buffer.BlockCopy(csvBytes, 0, content, preamble.Length, csvBytes.Length);
        return File(content, "text/csv", "users.csv");
    }

    /// <summary>
    /// 根据用户标识查询用户信息。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{userId}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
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
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetListAsync( [FromQuery] bool activeOnly, [FromQuery] int? departmentId, [FromQuery] string? keyword, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary>? users = await _queryBus.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
            activeOnly.ToGetUserListQuery(departmentId, keyword),
            cancellationToken);
        return this.OkApiResponse(users);
    }

    private static string BuildUserCsv(IReadOnlyCollection<UserSummary> users)
    {
        var builder = new StringBuilder();
        builder.AppendLine("UserId,DisplayName,Email,Status,Roles,CreatedAtUtc");
        foreach (UserSummary user in users)
        {
            string roles = string.Join("|", user.Roles);
            builder.Append(EscapeCsv(user.UserId)).Append(',')
                .Append(EscapeCsv(user.DisplayName)).Append(',')
                .Append(EscapeCsv(user.Email)).Append(',')
                .Append(EscapeCsv(user.Status)).Append(',')
                .Append(EscapeCsv(roles)).Append(',')
                .Append(user.CreatedAtUtc.ToString("O"))
                .AppendLine();
        }

        return builder.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool mustQuote = value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n');
        string escaped = value.Replace("\"", "\"\"");
        return mustQuote ? $"\"{escaped}\"" : escaped;
    }
}
