using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Models.Entities;
using Insight.Shared.Time.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetSystemStatusQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnAggregatedCountsAndCurrentTime_When_DataExists()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using AppDbContext context = new(options);
        context.HardwareProfiles.AddRange(
            new HardwareProfile { Fingerprint = "fp-1", MachineName = "srv-1", LastSeenAtUtc = new DateTime(2026, 3, 18, 1, 0, 0, DateTimeKind.Utc) },
            new HardwareProfile { Fingerprint = "fp-2", MachineName = "srv-2", LastSeenAtUtc = new DateTime(2026, 3, 18, 2, 0, 0, DateTimeKind.Utc) });
        context.AdminKeys.Add(new AdminKey
        {
            KeyHash = "hash-1",
            Salt = "salt-1",
            ExpiresAt = new DateTime(2026, 3, 19, 0, 0, 0, DateTimeKind.Utc)
        });
        context.RecoveryTokens.AddRange(
            new RecoveryToken { TokenHash = "token-1", ExpiresAt = new DateTime(2026, 3, 19, 0, 0, 0, DateTimeKind.Utc) },
            new RecoveryToken { TokenHash = "token-2", ExpiresAt = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc) },
            new RecoveryToken { TokenHash = "token-3", ExpiresAt = new DateTime(2026, 3, 21, 0, 0, 0, DateTimeKind.Utc) });
        await context.SaveChangesAsync();

        DateTime utcNow = new(2026, 3, 18, 3, 30, 0, DateTimeKind.Utc);
        Mock<ITimeProvider> timeProvider = new();
        timeProvider.SetupGet(item => item.UtcNow).Returns(utcNow);
        var handler = new GetSystemStatusQueryHandler(context, timeProvider.Object);

        var result = await handler.HandleAsync(new GetSystemStatusQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.HardwareProfileCount.Should().Be(2);
        result.Value.AdminKeyCount.Should().Be(1);
        result.Value.RecoveryTokenCount.Should().Be(3);
        result.Value.GeneratedAtUtc.Should().Be(utcNow);
    }
}
