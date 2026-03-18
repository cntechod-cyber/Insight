using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetSystemProtectionHistoryQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnLatestEntriesInDescendingOrder_When_LimitProvided()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using AppDbContext context = new(options);
        context.SystemProtectionStateHistories.AddRange(
            new SystemProtectionStateHistory
            {
                Mode = SystemProtectionMode.Normal,
                Reason = "normal",
                ChangedBy = "system",
                ChangedAtUtc = new DateTime(2026, 3, 18, 1, 0, 0, DateTimeKind.Utc)
            },
            new SystemProtectionStateHistory
            {
                Mode = SystemProtectionMode.ReadOnlyDegraded,
                Reason = "readonly",
                ChangedBy = "operator",
                ChangedAtUtc = new DateTime(2026, 3, 18, 2, 0, 0, DateTimeKind.Utc)
            },
            new SystemProtectionStateHistory
            {
                Mode = SystemProtectionMode.EmergencyLocked,
                Reason = "lockdown",
                ChangedBy = "admin",
                ChangedAtUtc = new DateTime(2026, 3, 18, 3, 0, 0, DateTimeKind.Utc)
            });
        await context.SaveChangesAsync();
        var handler = new GetSystemProtectionHistoryQueryHandler(context);

        var result = await handler.HandleAsync(new GetSystemProtectionHistoryQuery { Limit = 2 }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().HaveCount(2);
        result.Value.Select(item => item.Reason).Should().ContainInOrder("lockdown", "readonly");
    }

    [Test]
    public async Task Should_ClampLimitToAtLeastOne_When_QueryLimitIsInvalid()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using AppDbContext context = new(options);
        context.SystemProtectionStateHistories.AddRange(
            new SystemProtectionStateHistory
            {
                Mode = SystemProtectionMode.Normal,
                Reason = "older",
                ChangedBy = "system",
                ChangedAtUtc = new DateTime(2026, 3, 18, 1, 0, 0, DateTimeKind.Utc)
            },
            new SystemProtectionStateHistory
            {
                Mode = SystemProtectionMode.ReadOnlyDegraded,
                Reason = "latest",
                ChangedBy = "operator",
                ChangedAtUtc = new DateTime(2026, 3, 18, 2, 0, 0, DateTimeKind.Utc)
            });
        await context.SaveChangesAsync();
        var handler = new GetSystemProtectionHistoryQueryHandler(context);

        var result = await handler.HandleAsync(new GetSystemProtectionHistoryQuery { Limit = 0 }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().ContainSingle();
        result.Value.Single().Reason.Should().Be("latest");
    }
}
