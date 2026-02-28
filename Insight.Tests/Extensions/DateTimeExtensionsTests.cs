using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

public class DateTimeExtensionsTests
{
    [Test]
    public void ToUnixTimestampMilliseconds_ShouldReturnCorrectValue()
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var result = dateTime.ToUnixTimestampMilliseconds();
        result.Should().Be(0);
    }

    [Test]
    public void ToUnixTimestampSeconds_ShouldReturnCorrectValue()
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var result = dateTime.ToUnixTimestampSeconds();
        result.Should().Be(0);
    }

    [Test]
    public void FromUnixTimestampMilliseconds_ShouldReturnCorrectDateTime()
    {
        var timestamp = 0L;
        var result = DateTimeExtensions.FromUnixTimestampMilliseconds(timestamp);
        result.Should().Be(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Test]
    public void FromUnixTimestampSeconds_ShouldReturnCorrectDateTime()
    {
        var timestamp = 0L;
        var result = DateTimeExtensions.FromUnixTimestampSeconds(timestamp);
        result.Should().Be(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Test]
    public void StartOfDay_ShouldReturnMidnight()
    {
        var dateTime = new DateTime(2024, 6, 15, 14, 30, 45);
        var result = dateTime.StartOfDay();
        result.Should().Be(new DateTime(2024, 6, 15, 0, 0, 0));
    }

    [Test]
    public void EndOfDay_ShouldReturnEndOfDay()
    {
        var dateTime = new DateTime(2024, 6, 15, 14, 30, 45);
        var result = dateTime.EndOfDay();
        
        result.Date.Should().Be(new DateTime(2024, 6, 15));
        result.TimeOfDay.Should().Be(TimeSpan.FromDays(1).Subtract(TimeSpan.FromTicks(1)));
    }

    [Test]
    public void StartOfWeek_ShouldReturnMonday()
    {
        var dateTime = new DateTime(2024, 6, 20);
        var result = dateTime.StartOfWeek();
        result.DayOfWeek.Should().Be(DayOfWeek.Monday);
    }

    [Test]
    public void StartOfMonth_ShouldReturnFirstDayOfMonth()
    {
        var dateTime = new DateTime(2024, 6, 15);
        var result = dateTime.StartOfMonth();
        result.Should().Be(new DateTime(2024, 6, 1));
    }

    [Test]
    public void EndOfMonth_ShouldReturnLastDayOfMonth()
    {
        var dateTime = new DateTime(2024, 6, 15);
        var result = dateTime.EndOfMonth();
        result.Month.Should().Be(6);
        result.Day.Should().Be(30);
    }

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

    [Test]
    public void IsToday_ShouldReturnTrueForToday()
    {
        var result = DateTime.Now.IsToday();
        result.Should().BeTrue();
    }

    [Test]
    public void IsYesterday_ShouldReturnTrueForYesterday()
    {
        var result = DateTime.Now.AddDays(-1).IsYesterday();
        result.Should().BeTrue();
    }

    [Test]
    public void IsTomorrow_ShouldReturnTrueForTomorrow()
    {
        var result = DateTime.Now.AddDays(1).IsTomorrow();
        result.Should().BeTrue();
    }
}
