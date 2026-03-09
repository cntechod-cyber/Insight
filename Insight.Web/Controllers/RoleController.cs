using Insight.Application.Interfaces;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/roles")]
[Route("api/roles")]
public sealed class RoleController : ControllerBase
{
    private readonly ICommandBus _commandBus;
    private readonly IQueryBus _queryBus;

    public RoleController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        CreateRoleCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<CreateRoleCommand, RoleSummary>(command, cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "create role failed");
    }

    [HttpPut("{roleName}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] string roleName, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        UpdateRoleCommand command = request.ToCommand(roleName);
        object result = await _commandBus.SendAsync<UpdateRoleCommand, RoleSummary>(command, cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "update role failed");
    }

    [HttpGet]
    public async Task<IActionResult> GetListAsync([FromQuery] bool activeOnly, CancellationToken cancellationToken)
    {
        IReadOnlyList<RoleSummary>? roles = await _queryBus.SendAsync<GetRoleListQuery, IReadOnlyList<RoleSummary>>(
            activeOnly.ToGetRoleListQuery(),
            cancellationToken);
        return this.OkApiResponse(roles);
    }

    [HttpPost("{roleName}/disable")]
    public async Task<IActionResult> DisableAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        DisableRoleCommand command = new()
        {
            RoleName = roleName
        };
        object result = await _commandBus.SendAsync<DisableRoleCommand, RoleSummary>(command, cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "disable role failed");
    }

    [HttpDelete("{roleName}")]
    public async Task<IActionResult> DeleteAsync([FromRoute] string roleName, CancellationToken cancellationToken)
    {
        DeleteRoleCommand command = new()
        {
            RoleName = roleName
        };
        object result = await _commandBus.SendAsync<DeleteRoleCommand, RoleSummary>(command, cancellationToken);
        return this.ToCommandActionResult<RoleSummary>(result, "delete role failed");
    }
}
