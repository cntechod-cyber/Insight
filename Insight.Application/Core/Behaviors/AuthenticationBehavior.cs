using Insight.Application.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Behaviors;

/// <summary>
/// 认证行为，验证请求的用户身份。
/// </summary>
/// <typeparam name="TRequest">请求类型</typeparam>
/// <typeparam name="TResponse">响应类型</typeparam>
public class AuthenticationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 会话权限版本缺失时的错误消息。
    /// </summary>
    private const string SessionVersionMissingMessage = "当前会话缺少权限版本，请重新登录。";

    /// <summary>
    /// 日志记录器，用于输出认证行为日志。
    /// </summary>
    private readonly ILogger<AuthenticationBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 请求上下文访问器，用于读取当前用户身份。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;

    /// <summary>
    /// 用户权限会话版本存储。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore? _sessionVersionStore;

    /// <summary>
    /// 初始化认证行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    public AuthenticationBehavior(ILogger<AuthenticationBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 初始化认证行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="requestContextAccessor">请求上下文访问器</param>
    public AuthenticationBehavior(ILogger<AuthenticationBehavior<TRequest, TResponse>> logger, IRequestContextAccessor requestContextAccessor)
    {
        _logger = logger;
        _requestContextAccessor = requestContextAccessor;
    }

    /// <summary>
    /// 初始化认证行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="requestContextAccessor">请求上下文访问器</param>
    /// <param name="sessionVersionStore">用户权限会话版本存储</param>
    public AuthenticationBehavior(ILogger<AuthenticationBehavior<TRequest, TResponse>> logger, IRequestContextAccessor requestContextAccessor, IUserPermissionSessionVersionStore sessionVersionStore)
    {
        _logger = logger;
        _requestContextAccessor = requestContextAccessor;
        _sessionVersionStore = sessionVersionStore;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，验证用户身份。
    /// </summary>
    /// <param name="request">请求对象</param>
    /// <param name="next">下一个处理程序的委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的响应结果</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("AuthenticationBehavior running for {RequestType}", typeof(TRequest).Name);
        if (request is IAuthenticatedRequest authenticatedRequest && authenticatedRequest.RequireAuthentication)
        {
            if (_requestContextAccessor == null
                || !_requestContextAccessor.IsAuthenticated
                || string.IsNullOrWhiteSpace(_requestContextAccessor.UserId))
            {
                throw new Exceptions.ApplicationException("请求未通过认证。", "UNAUTHORIZED");
            }

            if (_sessionVersionStore != null)
            {
                string userId = _requestContextAccessor.UserId.Trim();
                string currentVersion = await _sessionVersionStore.GetOrCreateAsync(userId, cancellationToken);
                string? sessionVersion = _requestContextAccessor.SessionPermissionVersion?.Trim();
                if (string.IsNullOrWhiteSpace(sessionVersion))
                {
                    throw new Exceptions.ApplicationException(SessionVersionMissingMessage, "UNAUTHORIZED");
                }

                if (!string.Equals(sessionVersion, currentVersion, StringComparison.Ordinal))
                {
                    throw new Exceptions.ApplicationException("会话权限已失效，请刷新会话。", "UNAUTHORIZED");
                }
            }
        }

        return await next();
    }
}




