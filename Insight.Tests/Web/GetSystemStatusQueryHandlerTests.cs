using FluentAssertions;
using Insight.Application.Queries;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using License = Insight.Models.Entities.License;

namespace Insight.Tests.Web;

[TestFixture]
public class GetSystemStatusQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnCounts_When_DataExists()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-system-status-query")
            .Options;
        await using var dbContext = new AppDbContext(options);
        dbContext.Licenses.Add(new License { LicenseKey = "LIC-001", ExpiresAt = DateTime.UtcNow });
        dbContext.HardwareProfiles.Add(new HardwareProfile { Fingerprint = "hw-001", MachineName = "m1" });
        dbContext.AdminKeys.Add(new AdminKey { KeyHash = "k1", Salt = "s1", CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddDays(1) });
        dbContext.RecoveryTokens.Add(new RecoveryToken { Token = "r1", CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddDays(1) });
        await dbContext.SaveChangesAsync();
        var handler = new GetSystemStatusQueryHandler(dbContext);

        var result = await handler.HandleAsync(new GetSystemStatusQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.LicenseCount.Should().Be(1);
        result.Value.HardwareProfileCount.Should().Be(1);
        result.Value.AdminKeyCount.Should().Be(1);
        result.Value.RecoveryTokenCount.Should().Be(1);
    }
}
