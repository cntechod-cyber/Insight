using Insight.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Behaviors;

/// <summary>
/// 授权行为，验证用户是否有权执行请求操作。
/// </summary>
/// <typeparam name="TRequest">请求类型</typeparam>
/// <typeparam name="TResponse">响应类型</typeparam>
public class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    /// <summary>
    /// 日志记录器，用于输出授权行为日志。
    /// </summary>
    private readonly ILogger<AuthorizationBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// 请求上下文访问器，用于读取当前用户角色。
    /// </summary>
    private readonly IRequestContextAccessor? _requestContextAccessor;

    /// <summary>
    /// 角色权限校验器，用于校验角色与权限关系。
    /// </summary>
    private readonly IRolePermissionChecker? _rolePermissionChecker;

    /// <summary>
    /// 初始化授权行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    public AuthorizationBehavior(ILogger<AuthorizationBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 初始化授权行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="requestContextAccessor">请求上下文访问器</param>
    public AuthorizationBehavior(ILogger<AuthorizationBehavior<TRequest, TResponse>> logger, IRequestContextAccessor requestContextAccessor)
    {
        _logger = logger;
        _requestContextAccessor = requestContextAccessor;
    }

    /// <summary>
    /// 初始化授权行为实例。
    /// </summary>
    /// <param name="logger">日志记录器</param>
    /// <param name="requestContextAccessor">请求上下文访问器</param>
    /// <param name="rolePermissionChecker">角色权限校验器</param>
    public AuthorizationBehavior(ILogger<AuthorizationBehavior<TRequest, TResponse>> logger, IRequestContextAccessor requestContextAccessor, IRolePermissionChecker rolePermissionChecker)
    {
        _logger = logger;
        _requestContextAccessor = requestContextAccessor;
        _rolePermissionChecker = rolePermissionChecker;
    }

    /// <summary>
    /// 异步处理请求或调用下一个处理程序，检查用户权限。
    /// </summary>
    /// <param name="request">请求对象</param>
    /// <param name="next">下一个处理程序的委托</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示异步操作的响应结果</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogDebug("AuthorizationBehavior running for {RequestType}", typeof(TRequest).Name);
        if (request is IRequiredPermissionRequest permissionRequest && permissionRequest.RequiredPermissions.Count > 0)
        {
            if (_requestContextAccessor == null || _requestContextAccessor.Roles.Count == 0)
            {
                throw new Exceptions.ApplicationException("当前用户没有访问该资源的权限。", "FORBIDDEN");
            }

            if (_rolePermissionChecker == null)
            {
                throw new Exceptions.ApplicationException("权限校验服务不可用。", "FORBIDDEN");
            }

            bool hasPermission = await _rolePermissionChecker.HasAnyPermissionAsync(
                _requestContextAccessor.Roles,
                permissionRequest.RequiredPermissions,
                cancellationToken);
            if (!hasPermission)
            {
                throw new Exceptions.ApplicationException("当前用户没有访问该资源的权限。", "FORBIDDEN");
            }
        }

        bool hasPermissionPolicy = request is IRequiredPermissionRequest requiredPermissionRequest && requiredPermissionRequest.RequiredPermissions.Count > 0;
        if (!hasPermissionPolicy && request is IAuthorizedRequest authorizedRequest && authorizedRequest.RequiredRoles.Count > 0)
        {
            if (_requestContextAccessor == null || _requestContextAccessor.Roles.Count == 0)
            {
                throw new Exceptions.ApplicationException("当前用户没有访问该资源的权限。", "FORBIDDEN");
            }

            bool isAuthorized = authorizedRequest.RequiredRoles.Any(requiredRole =>
                _requestContextAccessor.Roles.Any(role => string.Equals(role, requiredRole, StringComparison.OrdinalIgnoreCase)));
            if (!isAuthorized)
            {
                throw new Exceptions.ApplicationException("当前用户没有访问该资源的权限。", "FORBIDDEN");
            }
        }

        return await next();
    }
}
