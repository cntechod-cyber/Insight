using FluentAssertions;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Infrastructure.Services.Handlers;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GetLicenseQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnSummary_When_LicenseExists()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-license-query-exists")
            .Options;
        await using var dbContext = new AppDbContext(options);
        dbContext.Licenses.Add(new License
        {
            LicenseKey = "LIC-001",
            Status = LicenseStatus.Active,
            ActivatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            HardwareFingerprint = "hw-001"
        });
        await dbContext.SaveChangesAsync();
        var handler = new GetLicenseQueryHandler(dbContext);

        var result = await handler.HandleAsync(new GetLicenseQuery { LicenseKey = "LIC-001" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.LicenseKey.Should().Be("LIC-001");
    }

    [Test]
    public async Task Should_ReturnNull_When_LicenseMissing()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-license-query-missing")
            .Options;
        await using var dbContext = new AppDbContext(options);
        var handler = new GetLicenseQueryHandler(dbContext);

        var result = await handler.HandleAsync(new GetLicenseQuery { LicenseKey = "LIC-404" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_LicenseKeyIsEmpty()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-license-query-invalid")
            .Options;
        await using var dbContext = new AppDbContext(options);
        var handler = new GetLicenseQueryHandler(dbContext);

        var result = await handler.HandleAsync(new GetLicenseQuery { LicenseKey = string.Empty }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_KEY_REQUIRED");
    }
}
