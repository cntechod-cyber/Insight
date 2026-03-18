using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.UserProfileManagement.Controllers.Api;

/// <summary>
/// 用户扩展资料 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/user-profiles")]
[Route("api/user-profiles")]
public class UserProfileController : ControllerBase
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
    /// 初始化用户扩展资料控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public UserProfileController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 新增或更新字段定义。
    /// </summary>
    /// <param name="request">字段定义请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpPost("fields")]
    public async Task<IActionResult> UpsertFieldDefinitionAsync([FromBody] UpsertUserProfileFieldDefinitionRequest request, CancellationToken cancellationToken)
    {
        UpsertUserProfileFieldDefinitionCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<UpsertUserProfileFieldDefinitionCommand, UserProfileFieldDefinitionSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileFieldDefinitionSummary>(result, "upsert user profile field definition failed");
    }

    /// <summary>
    /// 新增或更新字段模块授权。
    /// </summary>
    /// <param name="request">字段模块授权请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpPost("grants")]
    public async Task<IActionResult> UpsertFieldGrantAsync([FromBody] UpsertUserProfileFieldGrantRequest request, CancellationToken cancellationToken)
    {
        UpsertUserProfileFieldGrantCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<UpsertUserProfileFieldGrantCommand, UserProfileFieldGrantSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileFieldGrantSummary>(result, "upsert user profile field grant failed");
    }

    /// <summary>
    /// 新增或更新字段别名映射。
    /// </summary>
    /// <param name="request">字段别名映射请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpPost("aliases")]
    public async Task<IActionResult> UpsertFieldAliasAsync([FromBody] UpsertUserProfileFieldAliasRequest request, CancellationToken cancellationToken)
    {
        UpsertUserProfileFieldAliasCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<UpsertUserProfileFieldAliasCommand, UserProfileFieldAliasSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileFieldAliasSummary>(result, "upsert user profile field alias failed");
    }

    /// <summary>
    /// 新增或更新资料引用。
    /// </summary>
    /// <param name="request">资料引用请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpPost("references")]
    public async Task<IActionResult> UpsertReferenceAsync([FromBody] UpsertUserProfileValueReferenceRequest request, CancellationToken cancellationToken)
    {
        UpsertUserProfileValueReferenceCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<UpsertUserProfileValueReferenceCommand, UserProfileValueReferenceSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileValueReferenceSummary>(result, "upsert user profile reference failed");
    }

    /// <summary>
    /// 设置用户扩展资料字段值。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="fieldCode">字段编码。</param>
    /// <param name="request">字段值请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpPut("{userId}/fields/{fieldCode}")]
    public async Task<IActionResult> SetValueAsync([FromRoute] string userId, [FromRoute] string fieldCode, [FromBody] SetUserProfileValueRequest request, CancellationToken cancellationToken)
    {
        SetUserProfileValueCommand command = request.ToCommand(userId, fieldCode);
        object result = await _commandBus.SendAsync<SetUserProfileValueCommand, UserProfileValueItem>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileValueItem>(result, "set user profile value failed");
    }

    /// <summary>
    /// 删除用户扩展资料字段值。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="fieldCode">字段编码。</param>
    /// <param name="request">删除请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>处理结果。</returns>
    [HttpDelete("{userId}/fields/{fieldCode}")]
    public async Task<IActionResult> DeleteValueAsync([FromRoute] string userId, [FromRoute] string fieldCode, [FromBody] DeleteUserProfileValueRequest request, CancellationToken cancellationToken)
    {
        DeleteUserProfileValueCommand command = request.ToCommand(userId, fieldCode);
        object result = await _commandBus.SendAsync<DeleteUserProfileValueCommand, UserProfileValueItem>(command, cancellationToken);
        return this.ToCommandActionResult<UserProfileValueItem>(result, "delete user profile value failed");
    }

    /// <summary>
    /// 获取用户扩展资料。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="moduleName">业务模块名称。</param>
    /// <param name="fieldCodes">字段编码列表，使用逗号分隔。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetAsync([FromRoute] string userId, [FromQuery] string moduleName, [FromQuery] string? fieldCodes, CancellationToken cancellationToken)
    {
        GetUserProfileQuery query = moduleName.ToGetUserProfileQuery(userId, fieldCodes);
        UserProfileDetail? detail = await _queryBus.SendAsync<GetUserProfileQuery, UserProfileDetail>(query, cancellationToken);
        if (detail == null)
        {
            return this.NotFoundApiResponse("user profile not found", "USER_PROFILE_NOT_FOUND");
        }

        return this.OkApiResponse(detail);
    }

    /// <summary>
    /// 获取当前模块可见的字段目录。
    /// </summary>
    /// <param name="moduleName">业务模块名称。</param>
    /// <param name="writableOnly">是否仅返回可写字段。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>字段目录结果。</returns>
    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalogAsync([FromQuery] string moduleName, [FromQuery] bool writableOnly, CancellationToken cancellationToken)
    {
        GetUserProfileFieldCatalogQuery query = moduleName.ToGetUserProfileFieldCatalogQuery(writableOnly);
        IReadOnlyList<UserProfileFieldCatalogItem>? items = await _queryBus.SendAsync<GetUserProfileFieldCatalogQuery, IReadOnlyList<UserProfileFieldCatalogItem>>(query, cancellationToken);
        return this.OkApiResponse(items ?? Array.Empty<UserProfileFieldCatalogItem>());
    }
}
