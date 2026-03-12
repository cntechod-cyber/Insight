using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;

namespace Insight.Shared.Extensions;

/// <summary>
/// DateTime 扩展方法类，提供日期时间操作的便捷方法。
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// 获取日期时间的 UTC 时间戳（毫秒）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>UTC 时间戳（毫秒）</returns>
    public static long ToUnixTimestampMilliseconds(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// 获取日期时间的 UTC 时间戳（秒）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>UTC 时间戳（秒）</returns>
    public static long ToUnixTimestampSeconds(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeSeconds();
    }

    /// <summary>
    /// 将 UTC 时间戳（毫秒）转换为 DateTime。
    /// </summary>
    /// <param name="timestamp">UTC 时间戳（毫秒）</param>
    /// <returns>DateTime</returns>
    public static DateTime FromUnixTimestampMilliseconds(long timestamp)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).UtcDateTime;
    }

    /// <summary>
    /// 将 UTC 时间戳（秒）转换为 DateTime。
    /// </summary>
    /// <param name="timestamp">UTC 时间戳（秒）</param>
    /// <returns>DateTime</returns>
    public static DateTime FromUnixTimestampSeconds(long timestamp)
    {
        return DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
    }

    /// <summary>
    /// 获取日期的开始时间（00:00:00）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>日期的开始时间</returns>
    public static DateTime StartOfDay(this DateTime dateTime)
    {
        return dateTime.Date;
    }

    /// <summary>
    /// 获取日期的结束时间（23:59:59.999）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>日期的结束时间</returns>
    public static DateTime EndOfDay(this DateTime dateTime)
    {
        return dateTime.Date.AddDays(1).AddTicks(-1);
    }

    /// <summary>
    /// 获取星期的开始时间（周一）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>星期的开始时间</returns>
    public static DateTime StartOfWeek(this DateTime dateTime)
    {
        var diff = (7 + (dateTime.DayOfWeek - DayOfWeek.Monday)) % 7;
        return dateTime.AddDays(-1 * diff).StartOfDay();
    }

    /// <summary>
    /// 获取月份的开始时间。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>月份的开始时间</returns>
    public static DateTime StartOfMonth(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, 1);
    }

    /// <summary>
    /// 获取月份的结束时间。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <returns>月份的结束时间</returns>
    public static DateTime EndOfMonth(this DateTime dateTime)
    {
        return dateTime.StartOfMonth().AddMonths(1).AddTicks(-1);
    }

    /// <summary>
    /// 判断日期时间是否在指定范围内（包括边界）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <param name="start">范围起始</param>
    /// <param name="end">范围结束</param>
    /// <returns>如果在范围内返回 true，否则返回 false</returns>
    public static bool IsBetween(this DateTime dateTime, DateTime start, DateTime end)
    {
        return dateTime >= start && dateTime <= end;
    }

    /// <summary>
    /// 判断日期时间是否为今天。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <param name="timeProvider">时间提供程序</param>
    /// <returns>如果为今天返回 true，否则返回 false</returns>
    public static bool IsToday(this DateTime dateTime, ITimeProvider? timeProvider = null)
    {
        ITimeProvider provider = timeProvider ?? SystemTimeProvider.Instance;
        return dateTime.Date == provider.Today;
    }

    /// <summary>
    /// 判断日期时间是否为昨天。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <param name="timeProvider">时间提供程序</param>
    /// <returns>如果为昨天返回 true，否则返回 false</returns>
    public static bool IsYesterday(this DateTime dateTime, ITimeProvider? timeProvider = null)
    {
        ITimeProvider provider = timeProvider ?? SystemTimeProvider.Instance;
        return dateTime.Date == provider.Today.AddDays(-1);
    }

    /// <summary>
    /// 判断日期时间是否为明天。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <param name="timeProvider">时间提供程序</param>
    /// <returns>如果为明天返回 true，否则返回 false</returns>
    public static bool IsTomorrow(this DateTime dateTime, ITimeProvider? timeProvider = null)
    {
        ITimeProvider provider = timeProvider ?? SystemTimeProvider.Instance;
        return dateTime.Date == provider.Today.AddDays(1);
    }

    /// <summary>
    /// 获取相对时间描述（如：刚刚、5分钟前、2小时后）。
    /// </summary>
    /// <param name="dateTime">日期时间</param>
    /// <param name="timeProvider">时间提供程序</param>
    /// <returns>相对时间描述</returns>
    public static string ToRelativeString(this DateTime dateTime, ITimeProvider? timeProvider = null)
    {
        ITimeProvider provider = timeProvider ?? SystemTimeProvider.Instance;
        var timeSpan = provider.UtcNow - dateTime;

        if (timeSpan.TotalSeconds < 60)
        {
            return "刚刚";
        }

        if (timeSpan.TotalMinutes < 60)
        {
            return $"{(int)timeSpan.TotalMinutes}分钟前";
        }

        if (timeSpan.TotalHours < 24)
        {
            return $"{(int)timeSpan.TotalHours}小时前";
        }

        if (timeSpan.TotalDays < 30)
        {
            return $"{(int)timeSpan.TotalDays}天前";
        }

        if (timeSpan.TotalDays < 365)
        {
            return $"{(int)(timeSpan.TotalDays / 30)}个月前";
        }

        return $"{(int)(timeSpan.TotalDays / 365)}年前";
    }
}
