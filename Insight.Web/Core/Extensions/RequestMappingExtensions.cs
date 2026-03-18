using Insight.Application.Modules.PermissionManagement.Commands;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Queries;

namespace Insight.Web.Core.Extensions;

/// <summary>
/// 请求模型映射扩展方法。
/// </summary>
public static class RequestMappingExtensions
{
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
            IdempotencyKey = request.IdempotencyKey
        };
    }

    /// <summary>
    /// 将系统保护模式请求模型转换为保护模式命令。
    /// </summary>
    /// <param name="request">系统保护模式请求模型。</param>
    /// <returns>系统保护模式命令。</returns>
    public static SetSystemProtectionModeCommand ToCommand(this SystemProtectionModeRequest request)
    {
        return new SetSystemProtectionModeCommand
        {
            Mode = request.Mode,
            Reason = request.Reason,
            ChangedBy = request.ChangedBy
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
            Roles = request.Roles,
            PhoneNumber = request.PhoneNumber,
            AvatarUrl = request.AvatarUrl,
            DepartmentId = request.DepartmentId,
            Password = request.Password
        };
    }

    /// <summary>
    /// 将用户扩展资料字段定义请求模型转换为字段定义命令。
    /// </summary>
    /// <param name="request">字段定义请求模型。</param>
    /// <returns>字段定义命令。</returns>
    public static UpsertUserProfileFieldDefinitionCommand ToCommand(this UpsertUserProfileFieldDefinitionRequest request)
    {
        return new UpsertUserProfileFieldDefinitionCommand
        {
            FieldCode = request.FieldCode,
            DisplayName = request.DisplayName,
            ValueType = request.ValueType,
            IsSensitive = request.IsSensitive,
            IsEnabled = request.IsEnabled,
            IsRequired = request.IsRequired,
            MaxLength = request.MaxLength,
            RegexPattern = request.RegexPattern,
            OptionItems = request.OptionItems,
            GroupName = request.GroupName,
            SortOrder = request.SortOrder,
            Description = request.Description
        };
    }

    /// <summary>
    /// 将用户扩展资料字段模块授权请求模型转换为字段授权命令。
    /// </summary>
    /// <param name="request">字段授权请求模型。</param>
    /// <returns>字段授权命令。</returns>
    public static UpsertUserProfileFieldGrantCommand ToCommand(this UpsertUserProfileFieldGrantRequest request)
    {
        return new UpsertUserProfileFieldGrantCommand
        {
            ConsumerModuleName = request.ConsumerModuleName,
            FieldCode = request.FieldCode,
            CanRead = request.CanRead,
            CanWrite = request.CanWrite,
            IsEnabled = request.IsEnabled
        };
    }

    /// <summary>
    /// 将用户扩展资料字段别名映射请求模型转换为字段别名映射命令。
    /// </summary>
    /// <param name="request">字段别名映射请求模型。</param>
    /// <returns>字段别名映射命令。</returns>
    public static UpsertUserProfileFieldAliasCommand ToCommand(this UpsertUserProfileFieldAliasRequest request)
    {
        return new UpsertUserProfileFieldAliasCommand
        {
            ConsumerModuleName = request.ConsumerModuleName,
            AliasCode = request.AliasCode,
            FieldCode = request.FieldCode,
            IsEnabled = request.IsEnabled
        };
    }

    /// <summary>
    /// 将用户扩展资料值引用请求模型转换为资料引用命令。
    /// </summary>
    /// <param name="request">资料引用请求模型。</param>
    /// <returns>资料引用命令。</returns>
    public static UpsertUserProfileValueReferenceCommand ToCommand(this UpsertUserProfileValueReferenceRequest request)
    {
        return new UpsertUserProfileValueReferenceCommand
        {
            ConsumerModuleName = request.ConsumerModuleName,
            UserId = request.UserId,
            FieldCode = request.FieldCode,
            BusinessType = request.BusinessType,
            BusinessId = request.BusinessId
        };
    }

    /// <summary>
    /// 将设置用户扩展资料值请求模型转换为字段值命令。
    /// </summary>
    /// <param name="request">字段值请求模型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="fieldCode">字段编码。</param>
    /// <returns>字段值命令。</returns>
    public static SetUserProfileValueCommand ToCommand(this SetUserProfileValueRequest request, string userId, string fieldCode)
    {
        return new SetUserProfileValueCommand
        {
            UserId = userId,
            ConsumerModuleName = request.ConsumerModuleName,
            FieldCode = fieldCode,
            Value = request.Value
        };
    }

    /// <summary>
    /// 将删除用户扩展资料值请求模型转换为字段值删除命令。
    /// </summary>
    /// <param name="request">删除请求模型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="fieldCode">字段编码。</param>
    /// <returns>字段值删除命令。</returns>
    public static DeleteUserProfileValueCommand ToCommand(this DeleteUserProfileValueRequest request, string userId, string fieldCode)
    {
        return new DeleteUserProfileValueCommand
        {
            UserId = userId,
            ConsumerModuleName = request.ConsumerModuleName,
            FieldCode = fieldCode
        };
    }

    /// <summary>
    /// 将更新用户请求模型转换为更新用户命令。
    /// </summary>
    /// <param name="request">更新用户请求模型。</param>
    /// <param name="userId">目标用户标识。</param>
    /// <returns>更新用户命令。</returns>
    public static UpdateUserCommand ToCommand(this UpdateUserRequest request, string userId)
    {
        return new UpdateUserCommand
        {
            UserId = userId,
            DisplayName = request.DisplayName,
            Email = request.Email,
            Roles = request.Roles,
            PhoneNumber = request.PhoneNumber,
            AvatarUrl = request.AvatarUrl,
            DepartmentId = request.DepartmentId
        };
    }

    /// <summary>
    /// 将解除用户角色请求模型转换为解除角色命令。
    /// </summary>
    /// <param name="request">解除用户角色请求模型。</param>
    /// <param name="userId">用户标识。</param>
    /// <returns>解除用户角色命令。</returns>
    public static UnassignUserRoleCommand ToCommand(this UnassignUserRoleRequest request, string userId)
    {
        return new UnassignUserRoleCommand
        {
            UserId = userId,
            RoleName = request.RoleName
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
    /// 将用户标识和业务模块名称转换为用户扩展资料查询模型。
    /// </summary>
    /// <param name="moduleName">业务模块名称。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="fieldCodes">字段编码列表，使用逗号分隔。</param>
    /// <returns>用户扩展资料查询模型。</returns>
    public static GetUserProfileQuery ToGetUserProfileQuery(this string moduleName, string userId, string? fieldCodes)
    {
        string[] normalizedFieldCodes = string.IsNullOrWhiteSpace(fieldCodes)
            ? Array.Empty<string>()
            : fieldCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new GetUserProfileQuery
        {
            UserId = userId,
            ConsumerModuleName = moduleName,
            FieldCodes = normalizedFieldCodes
        };
    }

    /// <summary>
    /// 将业务模块名称转换为用户扩展资料字段目录查询模型。
    /// </summary>
    /// <param name="moduleName">业务模块名称。</param>
    /// <param name="writableOnly">是否仅返回可写字段。</param>
    /// <returns>字段目录查询模型。</returns>
    public static GetUserProfileFieldCatalogQuery ToGetUserProfileFieldCatalogQuery(this string moduleName, bool writableOnly)
    {
        return new GetUserProfileFieldCatalogQuery
        {
            ConsumerModuleName = moduleName,
            WritableOnly = writableOnly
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
    /// 将启用状态与部门、关键字参数转换为用户列表查询模型。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用用户。</param>
    /// <param name="departmentId">部门标识。</param>
    /// <param name="keyword">搜索关键字。</param>
    /// <returns>用户列表查询模型。</returns>
    public static GetUserListQuery ToGetUserListQuery(this bool activeOnly, int? departmentId, string? keyword)
    {
        return new GetUserListQuery
        {
            ActiveOnly = activeOnly,
            DepartmentId = departmentId,
            Keyword = keyword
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

    /// <summary>
    /// 将批量授予角色权限请求模型转换为批量授予角色权限命令。
    /// </summary>
    /// <param name="request">批量授予角色权限请求模型。</param>
    /// <param name="roleName">角色名称。</param>
    /// <returns>批量授予角色权限命令。</returns>
    public static BatchGrantRolePermissionsCommand ToCommand(this BatchGrantRolePermissionsRequest request, string roleName)
    {
        return new BatchGrantRolePermissionsCommand
        {
            RoleName = roleName,
            PermissionNames = request.PermissionNames,
            ResourceKeys = request.ResourceKeys,
            Mode = ParseGrantMode(request.Mode),
            InverseSelection = request.InverseSelection
        };
    }

    /// <summary>
    /// 将撤销角色权限请求模型转换为撤销角色权限命令。
    /// </summary>
    /// <param name="request">撤销角色权限请求模型。</param>
    /// <returns>撤销角色权限命令。</returns>
    public static RevokeRolePermissionCommand ToCommand(this RevokeRolePermissionRequest request)
    {
        return new RevokeRolePermissionCommand
        {
            RoleName = request.RoleName,
            PermissionName = request.PermissionName
        };
    }

    /// <summary>
    /// 将权限资源请求模型转换为新增或更新权限资源命令。
    /// </summary>
    /// <param name="request">权限资源请求模型。</param>
    /// <returns>新增或更新权限资源命令。</returns>
    public static UpsertPermissionResourceCommand ToCommand(this UpsertPermissionResourceRequest request)
    {
        return new UpsertPermissionResourceCommand
        {
            ResourceKey = request.ResourceKey,
            Name = request.Name,
            DisplayName = request.DisplayName,
            ResourceType = request.ResourceType,
            Module = request.Module,
            PermissionName = request.PermissionName,
            ParentResourceKey = request.ParentResourceKey
        };
    }

    /// <summary>
    /// 将刷新用户权限请求模型转换为刷新用户权限命令。
    /// </summary>
    /// <param name="request">刷新用户权限请求模型。</param>
    /// <returns>刷新用户权限命令。</returns>
    public static RefreshUserPermissionsCommand ToCommand(this RefreshUserPermissionsRequest request)
    {
        return new RefreshUserPermissionsCommand
        {
            UserId = request.UserId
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

    /// <summary>
    /// 将角色名称转换为角色权限树查询模型。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <returns>角色权限树查询模型。</returns>
    public static GetRolePermissionTreeQuery ToGetRolePermissionTreeQuery(this string roleName)
    {
        return new GetRolePermissionTreeQuery
        {
            RoleName = roleName
        };
    }

    /// <summary>
    /// 将启用状态筛选参数转换为角色列表查询模型。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用角色。</param>
    /// <returns>角色列表查询模型。</returns>
    public static GetRoleListQuery ToGetRoleListQuery(this bool activeOnly)
    {
        return new GetRoleListQuery
        {
            ActiveOnly = activeOnly
        };
    }

    /// <summary>
    /// 将角色列表筛选参数转换为角色列表查询模型。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用角色。</param>
    /// <param name="name">角色名称筛选。</param>
    /// <param name="status">角色状态筛选。</param>
    /// <param name="dataScope">数据范围筛选。</param>
    /// <param name="createdFrom">创建时间起始筛选。</param>
    /// <param name="createdTo">创建时间结束筛选。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="keyword">关键字搜索。</param>
    /// <returns>角色列表查询模型。</returns>
    public static GetRoleListQuery ToGetRoleListQuery(this bool activeOnly, string? name, string? status, string? dataScope, DateTime? createdFrom, DateTime? createdTo, int page, int pageSize, string? keyword)
    {
        return new GetRoleListQuery
        {
            ActiveOnly = activeOnly,
            Name = name,
            Status = status,
            DataScope = dataScope,
            CreatedFrom = createdFrom,
            CreatedTo = createdTo,
            Page = page,
            PageSize = pageSize,
            Keyword = keyword
        };
    }

    /// <summary>
    /// 将用户标识转换为用户最终权限查询模型。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <returns>用户最终权限查询模型。</returns>
    public static GetUserEffectivePermissionsQuery ToGetUserEffectivePermissionsQuery(this string userId)
    {
        return new GetUserEffectivePermissionsQuery
        {
            UserId = userId
        };
    }

    /// <summary>
    /// 将角色名与分页参数转换为角色用户查询模型。
    /// </summary>
    /// <param name="roleName">角色名称。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <returns>角色用户查询模型。</returns>
    public static GetRoleUsersQuery ToGetRoleUsersQuery(this string roleName, int page, int pageSize)
    {
        return new GetRoleUsersQuery
        {
            RoleName = roleName,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// 将创建角色请求模型转换为创建角色命令。
    /// </summary>
    /// <param name="request">创建角色请求模型。</param>
    /// <returns>创建角色命令。</returns>
    public static CreateRoleCommand ToCommand(this CreateRoleRequest request)
    {
        return new CreateRoleCommand
        {
            RoleName = request.RoleName,
            Description = request.Description,
            DataScope = request.DataScope
        };
    }

    /// <summary>
    /// 将更新角色请求模型转换为更新角色命令。
    /// </summary>
    /// <param name="request">更新角色请求模型。</param>
    /// <param name="roleName">目标角色名称。</param>
    /// <returns>更新角色命令。</returns>
    public static UpdateRoleCommand ToCommand(this UpdateRoleRequest request, string roleName)
    {
        return new UpdateRoleCommand
        {
            RoleName = roleName,
            NewRoleName = request.NewRoleName,
            Description = request.Description,
            DataScope = request.DataScope
        };
    }

    /// <summary>
    /// 将复制角色请求模型转换为复制角色命令。
    /// </summary>
    /// <param name="request">复制角色请求模型。</param>
    /// <param name="roleName">源角色名称。</param>
    /// <returns>复制角色命令。</returns>
    public static CopyRoleCommand ToCommand(this CopyRoleRequest request, string roleName)
    {
        return new CopyRoleCommand
        {
            SourceRoleName = roleName,
            NewRoleName = request.NewRoleName,
            Description = request.Description
        };
    }

    private static PermissionGrantMode ParseGrantMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
        {
            return PermissionGrantMode.Replace;
        }

        return mode.Trim().ToLowerInvariant() switch
        {
            "replace" => PermissionGrantMode.Replace,
            "add" => PermissionGrantMode.Add,
            "remove" => PermissionGrantMode.Remove,
            _ => (PermissionGrantMode)0
        };
    }
}


