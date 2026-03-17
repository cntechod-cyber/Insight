using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

/// <summary>
/// DateTimeExtensions 日期时间扩展方法测试，验证各种日期时间操作的正确性。
/// </summary>
public class DateTimeExtensionsTests
{
    /// <summary>
    /// 测试将 UTC 时间转换为毫秒时间戳应返回正确的值。
    /// 预期：Unix 纪元时间返回 0。
    /// </summary>
    [Test]
    public void ToUnixTimestampMilliseconds_ShouldReturnCorrectValue()
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var result = dateTime.ToUnixTimestampMilliseconds();
        result.Should().Be(0);
    }

    /// <summary>
    /// 测试将 UTC 时间转换为秒时间戳应返回正确的值。
    /// 预期：Unix 纪元时间返回 0。
    /// </summary>
    [Test]
    public void ToUnixTimestampSeconds_ShouldReturnCorrectValue()
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var result = dateTime.ToUnixTimestampSeconds();
        result.Should().Be(0);
    }

    /// <summary>
    /// 测试将毫秒时间戳转换为 DateTime 应返回正确的日期时间。
    /// 预期：时间戳 0 返回 Unix 纪元时间。
    /// </summary>
    [Test]
    public void FromUnixTimestampMilliseconds_ShouldReturnCorrectDateTime()
    {
        var timestamp = 0L;
        var result = DateTimeExtensions.FromUnixTimestampMilliseconds(timestamp);
        result.Should().Be(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    /// <summary>
    /// 测试将秒时间戳转换为 DateTime 应返回正确的日期时间。
    /// 预期：时间戳 0 返回 Unix 纪元时间。
    /// </summary>
    [Test]
    public void FromUnixTimestampSeconds_ShouldReturnCorrectDateTime()
    {
        var timestamp = 0L;
        var result = DateTimeExtensions.FromUnixTimestampSeconds(timestamp);
        result.Should().Be(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    /// <summary>
    /// 测试获取日期的开始时间应返回午夜时间。
    /// 预期：返回当天的 00:00:00。
    /// </summary>
    [Test]
    public void StartOfDay_ShouldReturnMidnight()
    {
        var dateTime = new DateTime(2024, 6, 15, 14, 30, 45);
        var result = dateTime.StartOfDay();
        result.Should().Be(new DateTime(2024, 6, 15, 0, 0, 0));
    }

    /// <summary>
    /// 测试获取日期的结束时间应返回当天最晚时间。
    /// 预期：返回 23:59:59.999。
    /// </summary>
    [Test]
    public void EndOfDay_ShouldReturnEndOfDay()
    {
        var dateTime = new DateTime(2024, 6, 15, 14, 30, 45);
        var result = dateTime.EndOfDay();

        result.Date.Should().Be(new DateTime(2024, 6, 15));
        result.TimeOfDay.Should().Be(TimeSpan.FromDays(1).Subtract(TimeSpan.FromTicks(1)));
    }

    /// <summary>
    /// 测试获取星期的开始时间应返回周一。
    /// 预期：返回本周的周一日期。
    /// </summary>
    [Test]
    public void StartOfWeek_ShouldReturnMonday()
    {
        var dateTime = new DateTime(2024, 6, 20);
        var result = dateTime.StartOfWeek();
        result.DayOfWeek.Should().Be(DayOfWeek.Monday);
    }

    /// <summary>
    /// 测试获取月份的开始时间应返回当月第一天。
    /// 预期：返回当月 1 日。
    /// </summary>
    [Test]
    public void StartOfMonth_ShouldReturnFirstDayOfMonth()
    {
        var dateTime = new DateTime(2024, 6, 15);
        var result = dateTime.StartOfMonth();
        result.Should().Be(new DateTime(2024, 6, 1));
    }

    /// <summary>
    /// 测试获取月份的结束时间应返回当月最后一天。
    /// 预期：返回当月最后一天的日期。
    /// </summary>
    [Test]
    public void EndOfMonth_ShouldReturnLastDayOfMonth()
    {
        var dateTime = new DateTime(2024, 6, 15);
        var result = dateTime.EndOfMonth();
        result.Month.Should().Be(6);
        result.Day.Should().Be(30);
    }

    /// <summary>
    /// 测试判断日期是否在指定范围内应返回正确结果。
    /// 预期：范围内返回 true，范围外返回 false。
    /// </summary>
    [TestCase("2024-06-15", "2024-06-10", "2024-06-20", true)]
    [TestCase("2024-06-15", "2024-06-15", "2024-06-15", true)]
    [TestCase("2024-06-15", "2024-06-16", "2024-06-20", false)]
    public void IsBetween_ShouldReturnCorrectResult(string dateStr, string startStr, string endStr, bool expected)
    {
        var dateTime = DateTime.Parse(dateStr);
        var start = DateTime.Parse(startStr);
        var end = DateTime.Parse(endStr);

        var result = dateTime.IsBetween(start, end);
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试判断日期是否为今天应返回正确结果。
    /// 预期：今天是今天返回 true。
    /// </summary>
    [Test]
    public void IsToday_ShouldReturnTrueForToday()
    {
        var result = DateTime.Now.IsToday();
        result.Should().BeTrue();
    }

    /// <summary>
    /// 测试判断日期是否为昨天应返回正确结果。
    /// 预期：昨天返回 true。
    /// </summary>
    [Test]
    public void IsYesterday_ShouldReturnTrueForYesterday()
    {
        var result = DateTime.Now.AddDays(-1).IsYesterday();
        result.Should().BeTrue();
    }

    /// <summary>
    /// 测试判断日期是否为明天应返回正确结果。
    /// 预期：明天返回 true。
    /// </summary>
    [Test]
    public void IsTomorrow_ShouldReturnTrueForTomorrow()
    {
        var result = DateTime.Now.AddDays(1).IsTomorrow();
        result.Should().BeTrue();
    }

    [TestCase(10, "刚刚")]
    [TestCase(10 * 60, "10分钟前")]
    [TestCase(3 * 60 * 60, "3小时前")]
    [TestCase(5 * 24 * 60 * 60, "5天前")]
    [TestCase(60 * 24 * 60 * 60, "2个月前")]
    [TestCase(800 * 24 * 60 * 60, "2年前")]
    public void ToRelativeString_ShouldReturnExpectedText(long secondsAgo, string expected)
    {
        var dateTime = DateTime.UtcNow.AddSeconds(-secondsAgo);

        var result = dateTime.ToRelativeString();

        result.Should().Be(expected);
    }

    [Test]
    public void IsToday_ShouldReturnFalseForNonToday()
    {
        var result = DateTime.Today.AddDays(2).IsToday();
        result.Should().BeFalse();
    }

    [Test]
    public void IsYesterday_ShouldReturnFalseForNonYesterday()
    {
        var result = DateTime.Today.IsYesterday();
        result.Should().BeFalse();
    }

    [Test]
    public void IsTomorrow_ShouldReturnFalseForNonTomorrow()
    {
        var result = DateTime.Today.IsTomorrow();
        result.Should().BeFalse();
    }
}
