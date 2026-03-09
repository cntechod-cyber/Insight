using FluentAssertions;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;

namespace Insight.Tests.Pagination;

[TestFixture]
public class PaginatedRequestTests
{
    [Test]
    public void Should_ReturnValid_When_ValuesWithinRange()
    {
        var request = new PaginatedRequest
        {
            PageIndex = 0,
            PageSize = 10
        };

        var result = request.Validate();

        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [Test]
    public void Should_ReturnInvalid_When_PageIndexNegative()
    {
        var request = new PaginatedRequest
        {
            PageIndex = -1,
            PageSize = 10
        };

        var result = request.Validate();

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("页索引不能小于 0");
    }

    [Test]
    public void Should_ReturnInvalid_When_PageSizeInvalid()
    {
        var request = new PaginatedRequest
        {
            PageIndex = 0,
            PageSize = 0
        };

        var result = request.Validate();

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("每页大小必须大于 0");
    }

    [Test]
    public void Should_ReturnInvalid_When_PageSizeTooLarge()
    {
        var request = new PaginatedRequest
        {
            PageIndex = 0,
            PageSize = 101
        };

        var result = request.Validate();

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("每页大小不能超过 100");
    }
}
