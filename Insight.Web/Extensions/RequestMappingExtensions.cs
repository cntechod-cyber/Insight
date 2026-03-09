using Insight.Application.Commands;
using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Application.Queries;
using Insight.Web.Models;

namespace Insight.Web.Extensions;

/// <summary>
/// 请求模型映射扩展方法。
/// </summary>
public static class RequestMappingExtensions
{
    /// <summary>
    /// 将授权激活请求模型转换为授权激活命令。
    /// </summary>
    /// <param name="request">授权激活请求模型。</param>
    /// <returns>授权激活命令。</returns>
    public static ActivateLicenseCommand ToCommand(this ActivateLicenseRequest request)
    {
        return new ActivateLicenseCommand
        {
            LicenseKey = request.LicenseKey,
            HardwareFingerprint = request.HardwareFingerprint,
            IdempotencyKey = request.IdempotencyKey
        };
    }

    /// <summary>
    /// 将系统恢复请求模型转换为系统恢复命令。
    /// </summary>
    /// <param name="request">系统恢复请求模型。</param>
    /// <returns>系统恢复命令。</returns>
    public static RecoverSystemCommand ToCommand(this RecoverSystemRequest request)
    {
        return new RecoverSystemCommand
        {
            AdminKey = request.AdminKey,
            RecoveryToken = request.RecoveryToken,
            IdempotencyKey = request.IdempotencyKey,
            HardwareFingerprint = request.HardwareFingerprint
        };
    }

    /// <summary>
    /// 将授权密钥转换为授权查询模型。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <returns>授权查询模型。</returns>
    public static GetLicenseQuery ToGetLicenseQuery(this string licenseKey)
    {
        return new GetLicenseQuery
        {
            LicenseKey = licenseKey
        };
    }

    /// <summary>
    /// 将功能开关名称转换为功能开关查询模型。
    /// </summary>
    /// <param name="flagName">功能开关名称。</param>
    /// <returns>功能开关查询模型。</returns>
    public static GetFeatureFlagQuery ToGetFeatureFlagQuery(this string flagName)
    {
        return new GetFeatureFlagQuery
        {
            FlagName = flagName
        };
    }

    /// <summary>
    /// 将创建用户请求模型转换为创建用户命令。
    /// </summary>
    /// <param name="request">创建用户请求模型。</param>
    /// <returns>创建用户命令。</returns>
    public static CreateUserCommand ToCommand(this CreateUserRequest request)
    {
        return new CreateUserCommand
        {
            UserId = request.UserId,
            DisplayName = request.DisplayName,
            Email = request.Email,
            Roles = request.Roles
        };
    }

    public static UpdateUserCommand ToCommand(this UpdateUserRequest request, string userId)
    {
        return new UpdateUserCommand
        {
            UserId = userId,
            DisplayName = request.DisplayName,
            Email = request.Email,
            Roles = request.Roles
        };
    }

    /// <summary>
    /// 将用户标识转换为用户查询模型。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <returns>用户查询模型。</returns>
    public static GetUserByUserIdQuery ToGetUserByUserIdQuery(this string userId)
    {
        return new GetUserByUserIdQuery
        {
            UserId = userId
        };
    }

    /// <summary>
    /// 将启用状态筛选参数转换为用户列表查询模型。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用用户。</param>
    /// <returns>用户列表查询模型。</returns>
    public static GetUserListQuery ToGetUserListQuery(this bool activeOnly)
    {
        return new GetUserListQuery
        {
            ActiveOnly = activeOnly
        };
    }

    /// <summary>
    /// 将授予角色权限请求模型转换为授予角色权限命令。
    /// </summary>
    /// <param name="request">授予角色权限请求模型。</param>
    /// <returns>授予角色权限命令。</returns>
    public static GrantRolePermissionCommand ToCommand(this GrantRolePermissionRequest request)
    {
        return new GrantRolePermissionCommand
        {
            RoleName = request.RoleName,
            PermissionName = request.PermissionName
        };
    }

    public static RevokeRolePermissionCommand ToCommand(this RevokeRolePermissionRequest request)
    {
        return new RevokeRolePermissionCommand
        {
            RoleName = request.RoleName,
            PermissionName = request.PermissionName
        };
    }

    /// <summary>
    /// 将角色名称转换为角色权限查询模型。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <returns>角色权限查询模型。</returns>
    public static GetRolePermissionsQuery ToGetRolePermissionsQuery(this string roleName)
    {
        return new GetRolePermissionsQuery
        {
            RoleName = roleName
        };
    }

    public static GetRoleListQuery ToGetRoleListQuery(this bool activeOnly)
    {
        return new GetRoleListQuery
        {
            ActiveOnly = activeOnly
        };
    }

    public static CreateRoleCommand ToCommand(this CreateRoleRequest request)
    {
        return new CreateRoleCommand
        {
            RoleName = request.RoleName,
            Description = request.Description
        };
    }

    public static UpdateRoleCommand ToCommand(this UpdateRoleRequest request, string roleName)
    {
        return new UpdateRoleCommand
        {
            RoleName = roleName,
            NewRoleName = request.NewRoleName,
            Description = request.Description
        };
    }
}
