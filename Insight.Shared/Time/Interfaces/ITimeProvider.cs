namespace Insight.Shared.Time.Interfaces
{
    /// <summary>
    /// 时间提供程序接口，定义获取当前时间的标准方法。
    /// 用于统一管理应用中的时间获取，便于测试时进行时间模拟。
    /// </summary>
    public interface ITimeProvider
    {
        /// <summary>
        /// 获取当前 UTC 时间。
        /// </summary>
        /// <returns>当前 UTC 时间</returns>
        DateTime UtcNow { get; }

        /// <summary>
        /// 获取当前本地时间。
        /// </summary>
        /// <returns>当前本地时间</returns>
        DateTime Now { get; }

        /// <summary>
        /// 获取当前时区信息。
        /// </summary>
        /// <returns>当前时区信息</returns>
        TimeZoneInfo TimeZone { get; }

        /// <summary>
        /// 获取今天日期（不含时间部分）。
        /// </summary>
        /// <returns>今天的日期</returns>
        DateTime Today { get; }

        /// <summary>
        /// 获取 UTC 时间戳（毫秒）。
        /// </summary>
        /// <returns>UTC 时间戳（毫秒）</returns>
        long UtcTimestampMilliseconds { get; }

        /// <summary>
        /// 获取 UTC 时间戳（秒）。
        /// </summary>
        /// <returns>UTC 时间戳（秒）</returns>
        long UtcTimestampSeconds { get; }

        /// <summary>
        /// 获取 Unix 纪元以来的天数。
        /// </summary>
        /// <returns>天数</returns>
        int UtcDays { get; }
    }
}
