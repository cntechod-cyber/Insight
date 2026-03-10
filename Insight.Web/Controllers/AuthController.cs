using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Models;
using Insight.Web.Extensions;
using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/auth")]
[Route("api/auth")]
/// <summary>
/// 类型定义。
/// </summary>
public sealed class AuthController : ControllerBase
{
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly ICommandBus _commandBus;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly IRequestContextAccessor _requestContextAccessor;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public AuthController(ICommandBus commandBus, IRequestContextAccessor requestContextAccessor)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _requestContextAccessor = requestContextAccessor ?? throw new ArgumentNullException(nameof(requestContextAccessor));
    }

    [HttpPost("login")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        LoginUserCommand command = new()
        {
            UserId = request.UserId,
            Password = request.Password,
            CaptchaToken = request.CaptchaToken,
            CaptchaCode = request.CaptchaCode,
            UserAgent = Request.Headers.UserAgent.ToString(),
            ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString()
        };
        object result = await _commandBus.SendAsync<LoginUserCommand, LoginResult>(command, cancellationToken);
        return this.ToCommandActionResult<LoginResult>(result, "login failed");
    }

    [HttpPost("login/challenge")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> RequestLoginChallengeAsync([FromBody] LoginChallengeRequest request, CancellationToken cancellationToken)
    {
        RequestLoginChallengeCommand command = new()
        {
            UserId = request.UserId
        };
        object result = await _commandBus.SendAsync<RequestLoginChallengeCommand, LoginChallengeResult>(command, cancellationToken);
        return this.ToCommandActionResult<LoginChallengeResult>(result, "login challenge failed");
    }

    [HttpPost("sso/login")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> SsoLoginAsync([FromBody] SsoLoginRequest request, CancellationToken cancellationToken)
    {
        SsoLoginCommand command = new()
        {
            Token = request.Token,
            UserAgent = Request.Headers.UserAgent.ToString(),
            ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString()
        };
        object result = await _commandBus.SendAsync<SsoLoginCommand, LoginResult>(command, cancellationToken);
        return this.ToCommandActionResult<LoginResult>(result, "sso login failed");
    }

    [HttpPost("logout")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> LogoutAsync([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        string token = request.Token;
        if (string.IsNullOrWhiteSpace(token)
            && Request.Headers.TryGetValue("X-Session-Token", out var headerToken))
        {
            token = headerToken.ToString();
        }

        LogoutUserCommand command = new()
        {
            Token = token
        };
        object result = await _commandBus.SendAsync<LogoutUserCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "logout failed");
    }

    [HttpPost("force-logout/{userId}")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> ForceLogoutAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        ForceLogoutUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<ForceLogoutUserCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "force logout failed");
    }

    [HttpPost("password/reset/request")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> RequestResetAsync([FromBody] RequestPasswordResetRequest request, CancellationToken cancellationToken)
    {
        RequestPasswordResetCommand command = new()
        {
            UserId = request.UserId
        };
        object result = await _commandBus.SendAsync<RequestPasswordResetCommand, PasswordResetTokenResult>(command, cancellationToken);
        return this.ToCommandActionResult<PasswordResetTokenResult>(result, "reset request failed");
    }

    [HttpPost("password/reset")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ResetPasswordCommand command = new()
        {
            UserId = request.UserId,
            Token = request.Token,
            NewPassword = request.NewPassword
        };
        object result = await _commandBus.SendAsync<ResetPasswordCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "reset password failed");
    }

    [HttpPost("password/update")]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IActionResult> UpdatePasswordAsync([FromBody] UpdatePasswordRequest request, CancellationToken cancellationToken)
    {
        string userId = _requestContextAccessor.UserId ?? string.Empty;
        UpdatePasswordCommand command = new()
        {
            UserId = userId,
            CurrentPassword = request.CurrentPassword,
            NewPassword = request.NewPassword
        };
        object result = await _commandBus.SendAsync<UpdatePasswordCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "update password failed");
    }
}
