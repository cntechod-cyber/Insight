namespace Insight.Shared.Time.Enums
{
    /// <summary>
    /// 时间提供程序类型枚举。
    /// </summary>
    public enum TimeProviderType
    {
        /// <summary>
        /// 系统时间，使用本地系统时钟。
        /// </summary>
        System = 0,

        /// <summary>
        /// UTC 时间，使用 UTC 时钟。
        /// </summary>
        Utc = 1,

        /// <summary>
        /// 冻结时间，用于测试时模拟时间。
        /// </summary>
        Frozen = 2
    }
}
