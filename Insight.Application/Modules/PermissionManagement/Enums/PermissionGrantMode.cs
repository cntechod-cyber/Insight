namespace Insight.Application.Modules.PermissionManagement.Enums;

/// <summary>
/// 权限分配模式。
/// </summary>
public enum PermissionGrantMode
{
    /// <summary>
    /// 替换模式。
    /// </summary>
    Replace = 1,

    /// <summary>
    /// 增量添加模式。
    /// </summary>
    Add = 2,

    /// <summary>
    /// 按集合移除模式。
    /// </summary>
    Remove = 3
}
