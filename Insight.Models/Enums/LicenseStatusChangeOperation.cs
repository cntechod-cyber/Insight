namespace Insight.Models.Enums;

/// <summary>
/// 许可证状态改变操作枚举。
/// </summary>
public enum LicenseStatusChangeOperation
{
    /// <summary>
    /// 降级：将许可证从 Active 改为 Expired。
    /// </summary>
    Downgrade,

    /// <summary>
    /// 锁定：禁止使用许可证，标记为 Revoked。
    /// </summary>
    Lock,

    /// <summary>
    /// 恢复：从 Revoked 恢复为 Active。
    /// </summary>
    Restore,

    /// <summary>
    /// 续期：延长许可证过期时间。
    /// </summary>
    Renew,

    /// <summary>
    /// 暂停：临时禁用许可证，但可恢复。
    /// </summary>
    Suspend
}
