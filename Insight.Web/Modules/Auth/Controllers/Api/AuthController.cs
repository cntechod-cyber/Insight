using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Models;
using Insight.Web.Core.Extensions;
using Insight.Web.Modules.Auth.Requests;
using Insight.Web.Services.Notifications.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Insight.Web.Modules.Auth.Controllers.Api;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/auth")]
[Route("api/auth")]
/// <summary>
/// 认证与登录相关的 API 控制器。
/// </summary>
public sealed class AuthController : ControllerBase
{
    /// <summary>
    /// 命令总线，用于发送认证相关命令。
    /// </summary>
    private readonly ICommandBus _commandBus;
    /// <summary>
    /// 请求上下文访问器，用于获取当前用户信息。
    /// </summary>
    private readonly IRequestContextAccessor _requestContextAccessor;
    /// <summary>
    /// 用户会话通知中心，用于推送会话失效事件。
    /// </summary>
    private readonly IUserSessionNotificationHub _notificationHub;

    /// <summary>
    /// 初始化认证控制器。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="requestContextAccessor">请求上下文访问器。</param>
    /// <param name="notificationHub">会话通知中心。</param>
    public AuthController(ICommandBus commandBus, IRequestContextAccessor requestContextAccessor, IUserSessionNotificationHub notificationHub)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _requestContextAccessor = requestContextAccessor ?? throw new ArgumentNullException(nameof(requestContextAccessor));
        _notificationHub = notificationHub ?? throw new ArgumentNullException(nameof(notificationHub));
    }

    [HttpPost("login")]
    /// <summary>
    /// 使用账号密码进行登录。
    /// </summary>
    /// <param name="request">登录请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录结果。</returns>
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
    /// 请求登录挑战码。
    /// </summary>
    /// <param name="request">挑战请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>挑战码请求结果。</returns>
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
    /// 通过单点登录令牌进行登录。
    /// </summary>
    /// <param name="request">单点登录请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录结果。</returns>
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
    /// 注销当前会话。
    /// </summary>
    /// <param name="request">注销请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>注销结果。</returns>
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
    /// 强制注销指定用户的会话。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>强制注销结果。</returns>
    public async Task<IActionResult> ForceLogoutAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        ForceLogoutUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<ForceLogoutUserCommand, bool>(command, cancellationToken);
        return this.ToCommandActionResult<bool>(result, "force logout failed");
    }

    [HttpGet("session/stream")]
    /// <summary>
    /// 获取会话失效事件的服务器推送流。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    public async Task GetSessionStreamAsync(CancellationToken cancellationToken)
    {
        string? userId = _requestContextAccessor.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        await foreach (var notification in _notificationHub.SubscribeAsync(userId, cancellationToken))
        {
            string payload = JsonSerializer.Serialize(notification);
            await Response.WriteAsync($"event: session_invalidated\ndata: {payload}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    [HttpPost("password/reset/request")]
    /// <summary>
    /// 请求重置密码令牌。
    /// </summary>
    /// <param name="request">重置密码请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置令牌结果。</returns>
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
    /// 使用重置令牌重置密码。
    /// </summary>
    /// <param name="request">重置密码请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置结果。</returns>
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
    /// 更新当前用户密码。
    /// </summary>
    /// <param name="request">更新密码请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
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



