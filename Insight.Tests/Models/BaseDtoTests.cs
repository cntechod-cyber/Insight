using FluentAssertions;
using Insight.Models.DTOs;
using NUnit.Framework;

namespace Insight.Tests.Models;

[TestFixture]
public class BaseDtoTests
{
    private sealed class SampleDto : BaseDto
    {
    }

    [Test]
    public void Should_SetAndReadProperties()
    {
        var dto = new SampleDto
        {
            Id = 5,
            CreatedAt = new DateTime(2026, 3, 9, 0, 0, 0, DateTimeKind.Utc),
            CreatedBy = "creator",
            UpdatedAt = new DateTime(2026, 3, 9, 1, 0, 0, DateTimeKind.Utc),
            UpdatedBy = "updater"
        };

        dto.Id.Should().Be(5);
        dto.CreatedAt.Should().Be(new DateTime(2026, 3, 9, 0, 0, 0, DateTimeKind.Utc));
        dto.CreatedBy.Should().Be("creator");
        dto.UpdatedAt.Should().NotBeNull();
        dto.UpdatedBy.Should().Be("updater");
    }
}
