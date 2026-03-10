using Insight.Application.Interfaces;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/departments")]
[Route("api/departments")]
/// <summary>
/// 类型定义。
/// </summary>
public sealed class DepartmentController : ControllerBase
{
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly ICommandBus _commandBus;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public DepartmentController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    [HttpGet]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> GetDepartmentsAsync([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<DepartmentSummary>? result = await _queryBus.SendAsync<
            GetDepartmentListQuery,
            IReadOnlyCollection<DepartmentSummary>>(
            new GetDepartmentListQuery { IncludeInactive = includeInactive },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    [HttpPost]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> CreateDepartmentAsync([FromBody] CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        CreateDepartmentCommand command = new()
        {
            DepartmentCode = request.DepartmentCode,
            Name = request.Name,
            ParentId = request.ParentId
        };
        object result = await _commandBus.SendAsync<CreateDepartmentCommand, DepartmentSummary>(command, cancellationToken);
        return this.ToCommandActionResult<DepartmentSummary>(result, "create department failed");
    }

    [HttpPut("{id:int}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UpdateDepartmentAsync([FromRoute] int id, [FromBody] UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        UpdateDepartmentCommand command = new()
        {
            Id = id,
            DepartmentCode = request.DepartmentCode,
            Name = request.Name,
            ParentId = request.ParentId
        };
        object result = await _commandBus.SendAsync<UpdateDepartmentCommand, DepartmentSummary>(command, cancellationToken);
        return this.ToCommandActionResult<DepartmentSummary>(result, "update department failed");
    }

    [HttpPost("{id:int}/enable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> EnableDepartmentAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        EnableDepartmentCommand command = new() { Id = id };
        object result = await _commandBus.SendAsync<EnableDepartmentCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "enable department failed");
    }

    [HttpPost("{id:int}/disable")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> DisableDepartmentAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        DisableDepartmentCommand command = new() { Id = id };
        object result = await _commandBus.SendAsync<DisableDepartmentCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "disable department failed");
    }
}
