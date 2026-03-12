namespace Insight.Models.Enums;

/// <summary>
/// 授权状态枚举。
/// </summary>
public enum LicenseStatus
{
    /// <summary>
    /// 待激活。
    /// </summary>
    Pending = 0,

    /// <summary>
    /// 已激活。
    /// </summary>
    Active = 1,

    /// <summary>
    /// 已过期。
    /// </summary>
    Expired = 2,

    /// <summary>
    /// 已吊销。
    /// </summary>
    Revoked = 3,

    /// <summary>
    /// 已暂停（临时禁用但可恢复）。
    /// </summary>
    Suspended = 4
}
