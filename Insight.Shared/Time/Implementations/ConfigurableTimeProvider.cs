namespace Insight.Shared.Time.Implementations
{
    /// <summary>
    /// 可配置时间提供程序实现，允许用户指定全局使用的时区。
    /// </summary>
    public class ConfigurableTimeProvider : Interfaces.ITimeProvider
    {
        private static TimeZoneInfo _defaultTimeZone = TimeZoneInfo.Local;

        /// <summary>
        /// 获取或设置默认时区。
        /// </summary>
        /// <remarks>
        /// 可以在应用启动时配置全局默认时区，例如：
        /// ConfigurableTimeProvider.DefaultTimeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");
        /// </remarks>
        public static TimeZoneInfo DefaultTimeZone
        {
            get => _defaultTimeZone;
            set => _defaultTimeZone = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// 初始化时间提供程序实例。
        /// </summary>
        public ConfigurableTimeProvider() { }

        /// <summary>
        /// 使用指定时区初始化时间提供程序实例。
        /// </summary>
        /// <param name="timeZone">时区信息</param>
        public ConfigurableTimeProvider(TimeZoneInfo timeZone)
        {
            _defaultTimeZone = timeZone ?? throw new ArgumentNullException(nameof(timeZone));
        }

        /// <summary>
        /// 获取当前 UTC 时间。
        /// </summary>
        /// <returns>当前 UTC 时间</returns>
        public DateTime UtcNow => DateTime.UtcNow;

        /// <summary>
        /// 获取当前本地时间（根据配置的默认时区）。
        /// </summary>
        /// <returns>当前本地时间</returns>
        public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _defaultTimeZone);

        /// <summary>
        /// 获取当前时区信息。
        /// </summary>
        /// <returns>当前时区信息</returns>
        public TimeZoneInfo TimeZone => _defaultTimeZone;

        /// <summary>
        /// 获取今天日期（不含时间部分，根据配置的默认时区）。
        /// </summary>
        /// <returns>今天的日期</returns>
        public DateTime Today => Now.Date;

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

        /// <summary>
        /// 将 UTC 时间转换为本地时间（根据配置的默认时区）。
        /// </summary>
        /// <param name="utcDateTime">UTC 时间</param>
        /// <returns>本地时间</returns>
        public DateTime ConvertToLocalTime(DateTime utcDateTime)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, _defaultTimeZone);
        }

        /// <summary>
        /// 将本地时间转换为 UTC 时间（根据配置的默认时区）。
        /// </summary>
        /// <param name="localDateTime">本地时间</param>
        /// <returns>UTC 时间</returns>
        public DateTime ConvertToUtcTime(DateTime localDateTime)
        {
            return TimeZoneInfo.ConvertTimeToUtc(localDateTime, _defaultTimeZone);
        }
    }
}
