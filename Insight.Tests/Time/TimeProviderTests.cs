using FluentAssertions;
using Insight.Shared.Time.Implementations;
using NUnit.Framework;

namespace Insight.Tests.Time;

/// <summary>
/// 时间提供程序测试类，包含对 SystemTimeProvider、FrozenTimeProvider 和 ConfigurableTimeProvider 的单元测试。
/// </summary>
public class TimeProviderTests
{
    /// <summary>
    /// 测试 SystemTimeProvider 是否返回有效的 UTC 时间。
    /// 预期：UtcNow 返回非空且 Kind 为 Utc 的 DateTime。
    /// </summary>
    [Test]
    public void Should_ReturnValidUtcTime_When_UsingSystemTimeProvider()
    {
        var provider = new SystemTimeProvider();
        var utcNow = provider.UtcNow;

        utcNow.Should().NotBe(default);
        utcNow.Kind.Should().Be(DateTimeKind.Utc);
    }

    /// <summary>
    /// 测试 SystemTimeProvider 是否返回有效的本地时间。
    /// 预期：Now 返回非空的本地时间。
    /// </summary>
    [Test]
    public void Should_ReturnValidLocalTime_When_UsingSystemTimeProvider()
    {
        var provider = new SystemTimeProvider();
        var now = provider.Now;

        now.Should().NotBe(default);
    }

    /// <summary>
    /// 测试 SystemTimeProvider 是否返回有效的时区信息。
    /// 预期：TimeZone 返回非 null 的 TimeZoneInfo。
    /// </summary>
    [Test]
    public void Should_ReturnTimeZone_When_UsingSystemTimeProvider()
    {
        var provider = new SystemTimeProvider();

        provider.TimeZone.Should().NotBeNull();
    }

    /// <summary>
    /// 测试 SystemTimeProvider 是否返回正确的今天日期。
    /// 预期：Today 返回 DateTime.Today。
    /// </summary>
    [Test]
    public void Should_ReturnToday_When_UsingSystemTimeProvider()
    {
        var provider = new SystemTimeProvider();

        provider.Today.Should().Be(DateTime.Today);
    }

    /// <summary>
    /// 测试 SystemTimeProvider 是否返回有效的 UTC 时间戳。
    /// 预期：UtcTimestampMilliseconds 和 UtcTimestampSeconds 均大于 0。
    /// </summary>
    [Test]
    public void Should_ReturnValidTimestamp_When_UsingSystemTimeProvider()
    {
        var provider = new SystemTimeProvider();

        provider.UtcTimestampMilliseconds.Should().BeGreaterThan(0);
        provider.UtcTimestampSeconds.Should().BeGreaterThan(0);
    }

    /// <summary>
    /// 测试 FrozenTimeProvider 冻结时间功能。
    /// 预期：调用 Freeze 后，IsFrozen 为 true，UtcNow 返回冻结的时间。
    /// </summary>
    [Test]
    public void Should_FreezeTime_When_CallingFreeze()
    {
        var provider = new FrozenTimeProvider();
        var frozenTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        provider.Freeze(frozenTime);

        provider.IsFrozen.Should().BeTrue();
        provider.UtcNow.Should().Be(frozenTime);
    }

    /// <summary>
    /// 测试 FrozenTimeProvider 重置时间功能。
    /// 预期：调用 Reset 后，IsFrozen 为 false。
    /// </summary>
    [Test]
    public void Should_ResetTime_When_CallingReset()
    {
        var provider = new FrozenTimeProvider();
        var frozenTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        provider.Freeze(frozenTime);
        provider.Reset();

        provider.IsFrozen.Should().BeFalse();
    }

    /// <summary>
    /// 测试 FrozenTimeProvider 支持指定时区冻结。
    /// 预期：调用 Freeze 时传入时区信息，TimeZone 返回指定的时区。
    /// </summary>
    [Test]
    public void Should_FreezeTimeWithTimeZone_When_CallingFreezeWithTimeZone()
    {
        var provider = new FrozenTimeProvider();
        var frozenTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");

        provider.Freeze(frozenTime, timeZone);

        provider.TimeZone.Should().Be(timeZone);
    }

    /// <summary>
    /// 测试 ConfigurableTimeProvider 支持配置默认时区。
    /// 预期：设置 DefaultTimeZone 后，新实例使用配置的时区。
    /// </summary>
    [Test]
    public void Should_UseConfiguredTimeZone_When_SettingDefaultTimeZone()
    {
        var originalTimeZone = ConfigurableTimeProvider.DefaultTimeZone;
        var chinaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");

        try
        {
            ConfigurableTimeProvider.DefaultTimeZone = chinaTimeZone;
            var provider = new ConfigurableTimeProvider();

            provider.TimeZone.Should().Be(chinaTimeZone);
        }
        finally
        {
            ConfigurableTimeProvider.DefaultTimeZone = originalTimeZone;
        }
    }

    /// <summary>
    /// 测试 ConfigurableTimeProvider 支持 UTC 时间转换为本地时间。
    /// 预期：ConvertToLocalTime 返回非 UTC 时间的本地时间。
    /// </summary>
    [Test]
    public void Should_ConvertTime_When_CallingConvertToLocalTime()
    {
        var chinaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");
        var provider = new ConfigurableTimeProvider(chinaTimeZone);
        var utcTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var localTime = provider.ConvertToLocalTime(utcTime);

        localTime.Should().NotBe(utcTime);
    }

    /// <summary>
    /// 测试 ConfigurableTimeProvider 支持本地时间转换为 UTC 时间。
    /// 预期：ConvertToUtcTime 返回 Kind 为 Utc 的时间。
    /// </summary>
    [Test]
    public void Should_ConvertToUtc_When_CallingConvertToUtcTime()
    {
        var chinaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");
        var provider = new ConfigurableTimeProvider(chinaTimeZone);
        var localTime = new DateTime(2024, 1, 1, 8, 0, 0, DateTimeKind.Unspecified);

        var utcTime = provider.ConvertToUtcTime(localTime);

        utcTime.Kind.Should().Be(DateTimeKind.Utc);
    }

    /// <summary>
    /// 测试 SystemTimeProvider 单例返回相同实例。
    /// 预期：多次访问 Instance 返回同一引用。
    /// </summary>
    [Test]
    public void Should_ReturnSameInstance_When_UsingSingleton()
    {
        var instance1 = SystemTimeProvider.Instance;
        var instance2 = SystemTimeProvider.Instance;

        instance1.Should().BeSameAs(instance2);
    }

    [Test]
    public void Should_Throw_When_SettingNullDefaultTimeZone()
    {
        var original = ConfigurableTimeProvider.DefaultTimeZone;

        Action action = () => ConfigurableTimeProvider.DefaultTimeZone = null!;

        action.Should().Throw<ArgumentNullException>();
        ConfigurableTimeProvider.DefaultTimeZone = original;
    }

    [Test]
    public void Should_ReturnFrozenTimestamps_When_Frozen()
    {
        var provider = new FrozenTimeProvider();
        var frozenTime = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        provider.Freeze(frozenTime);

        provider.UtcNow.Should().Be(frozenTime);
        provider.UtcTimestampSeconds.Should().Be(new DateTimeOffset(frozenTime).ToUnixTimeSeconds());
        provider.UtcTimestampMilliseconds.Should().Be(new DateTimeOffset(frozenTime).ToUnixTimeMilliseconds());
        provider.UtcDays.Should().Be((int)(provider.UtcTimestampSeconds / 86400));
    }

    [Test]
    public void Should_UseProvidedTimeZone_When_Constructed()
    {
        var timeZone = TimeZoneInfo.Utc;
        var provider = new ConfigurableTimeProvider(timeZone);

        provider.TimeZone.Should().Be(timeZone);
    }

    [Test]
    public void Should_ConvertBetweenUtcAndLocal()
    {
        var provider = new ConfigurableTimeProvider(TimeZoneInfo.Utc);
        var utc = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var local = provider.ConvertToLocalTime(utc);
        var back = provider.ConvertToUtcTime(local);

        local.Should().Be(utc);
        back.Should().Be(utc);
    }

    [Test]
    public void Should_ResetFrozenProvider()
    {
        var provider = new FrozenTimeProvider();
        provider.Freeze();

        provider.Reset();

        provider.IsFrozen.Should().BeFalse();
    }

    [Test]
    public void Should_FreezeWithTimeZone()
    {
        var provider = new FrozenTimeProvider();
        var utc = new DateTime(2024, 2, 3, 4, 5, 6, DateTimeKind.Utc);

        provider.Freeze(utc, TimeZoneInfo.Utc);

        provider.IsFrozen.Should().BeTrue();
        provider.TimeZone.Should().Be(TimeZoneInfo.Utc);
        provider.UtcNow.Should().Be(utc);
    }
}
