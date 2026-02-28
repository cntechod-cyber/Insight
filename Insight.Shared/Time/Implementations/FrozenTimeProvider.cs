namespace Insight.Shared.Time.Implementations;

/// <summary>
/// 冻结时间提供程序实现，用于测试时模拟时间。
/// 可以通过 Freeze 方法冻结时间，通过 Reset 方法恢复系统时间。
/// </summary>
public class FrozenTimeProvider : Interfaces.ITimeProvider
{
    /// <summary>
    /// 冻结的 UTC 时间。
    /// </summary>
    private DateTime _frozenUtcTime;

    /// <summary>
    /// 冻结的本地时间。
    /// </summary>
    private DateTime _frozenLocalTime;

    /// <summary>
    /// 冻结的时区。
    /// </summary>
    private TimeZoneInfo _frozenTimeZone = TimeZoneInfo.Local;

    /// <summary>
    /// 是否已冻结。
    /// </summary>
    private bool _isFrozen;

        /// <summary>
        /// 初始化冻结时间提供程序实例。
        /// </summary>
        public FrozenTimeProvider()
        {
            Reset();
        }

        /// <summary>
        /// 冻结时间到指定的 UTC 时间。
        /// </summary>
        /// <param name="utcDateTime">要冻结的 UTC 时间</param>
        /// <param name="timeZone">时区信息</param>
        public void Freeze(DateTime utcDateTime, TimeZoneInfo? timeZone = null)
        {
            _frozenUtcTime = utcDateTime;
            _frozenTimeZone = timeZone ?? TimeZoneInfo.Local;
            _frozenLocalTime = TimeZoneInfo.ConvertTimeFromUtc(_frozenUtcTime, _frozenTimeZone);
            _isFrozen = true;
        }

        /// <summary>
        /// 冻结时间到当前系统时间。
        /// </summary>
        public void Freeze()
        {
            Freeze(DateTime.UtcNow);
        }

        /// <summary>
        /// 重置为系统时间，取消冻结。
        /// </summary>
        public void Reset()
        {
            _frozenUtcTime = DateTime.UtcNow;
            _frozenLocalTime = DateTime.Now;
            _frozenTimeZone = TimeZoneInfo.Local;
            _isFrozen = false;
        }

        /// <summary>
        /// 获取时间是否处于冻结状态。
        /// </summary>
        /// <returns>如果已冻结返回 true，否则返回 false</returns>
        public bool IsFrozen => _isFrozen;

        /// <summary>
        /// 获取当前 UTC 时间。
        /// </summary>
        /// <returns>当前 UTC 时间</returns>
        public DateTime UtcNow => _isFrozen ? _frozenUtcTime : DateTime.UtcNow;

        /// <summary>
        /// 获取当前本地时间。
        /// </summary>
        /// <returns>当前本地时间</returns>
        public DateTime Now => _isFrozen ? _frozenLocalTime : DateTime.Now;

        /// <summary>
        /// 获取当前时区信息。
        /// </summary>
        /// <returns>当前时区信息</returns>
        public TimeZoneInfo TimeZone => _frozenTimeZone;

        /// <summary>
        /// 获取今天日期（不含时间部分）。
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
    }
