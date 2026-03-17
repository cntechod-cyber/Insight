using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.DepartmentManagement.Controllers.Api;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/departments")]
[Route("api/departments")]
/// <summary>
/// 部门管理 API 控制器。
/// </summary>
public sealed class DepartmentController : ControllerBase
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
    /// 初始化部门管理控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public DepartmentController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 查询部门列表。
    /// </summary>
    /// <param name="includeInactive">是否包含停用部门。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>部门列表。</returns>
    [HttpGet]
    public async Task<IActionResult> GetDepartmentsAsync([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<DepartmentSummary>? result = await _queryBus.SendAsync<
            GetDepartmentListQuery,
            IReadOnlyCollection<DepartmentSummary>>(
            new GetDepartmentListQuery { IncludeInactive = includeInactive },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    /// <summary>
    /// 创建部门。
    /// </summary>
    /// <param name="request">创建部门请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    [HttpPost]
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
    /// 更新部门。
    /// </summary>
    /// <param name="id">部门标识。</param>
    /// <param name="request">更新部门请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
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
    /// 启用部门。
    /// </summary>
    /// <param name="id">部门标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>启用结果。</returns>
    public async Task<IActionResult> EnableDepartmentAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        EnableDepartmentCommand command = new() { Id = id };
        object result = await _commandBus.SendAsync<EnableDepartmentCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "enable department failed");
    }

    [HttpPost("{id:int}/disable")]
    /// <summary>
    /// 禁用部门。
    /// </summary>
    /// <param name="id">部门标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用结果。</returns>
    public async Task<IActionResult> DisableDepartmentAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        DisableDepartmentCommand command = new() { Id = id };
        object result = await _commandBus.SendAsync<DisableDepartmentCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "disable department failed");
    }

    [HttpDelete("{id:int}")]
    /// <summary>
    /// 删除部门。
    /// </summary>
    /// <param name="id">部门标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<IActionResult> DeleteDepartmentAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        DeleteDepartmentCommand command = new() { Id = id };
        object result = await _commandBus.SendAsync<DeleteDepartmentCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "delete department failed");
    }
}



