using FluentAssertions;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class LicenseQueryCacheServiceTests
{
    [Test]
    public async Task Should_ReturnL1Value_When_SameKeyReadTwice()
    {
        var service = CreateService();
        int callCount = 0;

        LicenseSummary? first = await service.GetOrLoadAsync(
            "LIC-L1-001",
            _ =>
            {
                callCount++;
                return Task.FromResult<LicenseSummary?>(new LicenseSummary(1, "LIC-L1-001", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw"));
            },
            CancellationToken.None);
        LicenseSummary? second = await service.GetOrLoadAsync(
            "LIC-L1-001",
            _ =>
            {
                callCount++;
                return Task.FromResult<LicenseSummary?>(new LicenseSummary(1, "LIC-L1-001", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw"));
            },
            CancellationToken.None);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        callCount.Should().Be(1);
    }

    [Test]
    public async Task Should_BypassDataSource_When_KeyMarkedMissingByBloom()
    {
        var service = CreateService();
        int callCount = 0;

        LicenseSummary? first = await service.GetOrLoadAsync(
            "LIC-MISS-001",
            _ =>
            {
                callCount++;
                return Task.FromResult<LicenseSummary?>(null);
            },
            CancellationToken.None);
        LicenseSummary? second = await service.GetOrLoadAsync(
            "LIC-MISS-001",
            _ =>
            {
                callCount++;
                return Task.FromResult<LicenseSummary?>(new LicenseSummary(2, "LIC-MISS-001", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw"));
            },
            CancellationToken.None);

        first.Should().BeNull();
        second.Should().BeNull();
        callCount.Should().Be(1);
    }

    [Test]
    public async Task Should_PreferExistingBloom_When_KeyWasMarkedExisting()
    {
        var service = CreateService();
        await service.GetOrLoadAsync(
            "LIC-MISS-002",
            _ => Task.FromResult<LicenseSummary?>(null),
            CancellationToken.None);
        await service.MarkExistingAsync(
            new LicenseSummary(3, "LIC-MISS-002", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw"),
            CancellationToken.None);
        int callCount = 0;

        LicenseSummary? result = await service.GetOrLoadAsync(
            "LIC-MISS-002",
            _ =>
            {
                callCount++;
                return Task.FromResult<LicenseSummary?>(new LicenseSummary(3, "LIC-MISS-002", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw"));
            },
            CancellationToken.None);

        result.Should().NotBeNull();
        callCount.Should().Be(0);
    }

    private static LicenseQueryCacheService CreateService()
    {
        return new LicenseQueryCacheService(
            new MemoryCache(new MemoryCacheOptions()),
            new CachingProviderSettings(),
            new Mock<ILogger<LicenseQueryCacheService>>().Object);
    }
}
