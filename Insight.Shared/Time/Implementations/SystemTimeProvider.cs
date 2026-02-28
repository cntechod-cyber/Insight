namespace Insight.Shared.Time.Implementations
{
    /// <summary>
    /// 系统时间提供程序实现，使用系统时钟获取当前时间。
    /// </summary>
    public class SystemTimeProvider : Interfaces.ITimeProvider
    {
        /// <summary>
        /// 系统时间提供程序单例实例。
        /// </summary>
        public static readonly SystemTimeProvider Instance = new();

        /// <summary>
        /// 获取当前 UTC 时间。
        /// </summary>
        /// <returns>当前 UTC 时间</returns>
        public DateTime UtcNow => DateTime.UtcNow;

        /// <summary>
        /// 获取当前本地时间。
        /// </summary>
        /// <returns>当前本地时间</returns>
        public DateTime Now => DateTime.Now;

        /// <summary>
        /// 获取当前时区信息。
        /// </summary>
        /// <returns>当前时区信息</returns>
        public TimeZoneInfo TimeZone => TimeZoneInfo.Local;

        /// <summary>
        /// 获取今天日期（不含时间部分）。
        /// </summary>
        /// <returns>今天的日期</returns>
        public DateTime Today => DateTime.Today;

        /// <summary>
        /// 获取 UTC 时间戳（毫秒）。
        /// </summary>
        /// <returns>UTC 时间戳（毫秒）</returns>
        public long UtcTimestampMilliseconds => new DateTimeOffset(UtcNow).ToUnixTimeMilliseconds();

        /// <summary>
        /// 获取 UTC 时间戳（秒）。
        /// </summary>
        /// <returns>UTC 时间戳（秒）</returns>
        public long UtcTimestampSeconds => new DateTimeOffset(UtcNow).ToUnixTimeSeconds();

        /// <summary>
        /// 获取 Unix 纪元以来的天数。
        /// </summary>
        /// <returns>天数</returns>
        public int UtcDays => (int)(UtcTimestampSeconds / 86400);
    }
}
