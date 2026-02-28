using FluentAssertions;
using Insight.Shared.Pagination.Enums;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;
using Insight.Tests.Shared;

namespace Insight.Tests.Pagination;

/// <summary>
/// 分页请求测试。
/// </summary>
[TestFixture]
public class PaginatedRequestTests : TestBase
{
    /// <summary>
    /// 测试默认分页请求。
    /// </summary>
    [Test]
    public void Should_CreateRequestWithDefaults()
    {
        // Arrange & Act
        var request = new PaginatedRequest();

        // Assert
        request.PageIndex.Should().Be(0);
        request.PageSize.Should().Be(10);
        request.SortDirection.Should().Be(SortDirection.Ascending);
        request.SortField.Should().BeNull();
    }

    /// <summary>
    /// 测试设置分页参数。
    /// </summary>
    [Test]
    public void Should_SetPaginationParameters()
    {
        // Arrange
        var request = new PaginatedRequest
        {
            PageIndex = 5,
            PageSize = 20,
            SortField = "Name",
            SortDirection = SortDirection.Descending
        };

        // Assert
        request.PageIndex.Should().Be(5);
        request.PageSize.Should().Be(20);
        request.SortField.Should().Be("Name");
        request.SortDirection.Should().Be(SortDirection.Descending);
    }

    /// <summary>
    /// 测试有效的分页请求。
    /// </summary>
    [Test]
    public void Should_ValidateValidRequest()
    {
        // Arrange
        var request = new PaginatedRequest { PageIndex = 0, PageSize = 10 };

        // Act
        var (isValid, errorMessage) = request.Validate();

        // Assert
        isValid.Should().BeTrue();
        errorMessage.Should().BeNull();
    }

    /// <summary>
    /// 测试页索引为负数。
    /// </summary>
    [Test]
    public void Should_FailValidation_When_PageIndexIsNegative()
    {
        // Arrange
        var request = new PaginatedRequest { PageIndex = -1 };

        // Act
        var (isValid, errorMessage) = request.Validate();

        // Assert
        isValid.Should().BeFalse();
        errorMessage.Should().Contain("页索引");
    }

    /// <summary>
    /// 测试页大小为负数。
    /// </summary>
    [Test]
    public void Should_FailValidation_When_PageSizeIsNegative()
    {
        // Arrange
        var request = new PaginatedRequest { PageSize = -1 };

        // Act
        var (isValid, errorMessage) = request.Validate();

        // Assert
        isValid.Should().BeFalse();
        errorMessage.Should().Contain("每页大小");
    }

    /// <summary>
    /// 测试页大小为零。
    /// </summary>
    [Test]
    public void Should_FailValidation_When_PageSizeIsZero()
    {
        // Arrange
        var request = new PaginatedRequest { PageSize = 0 };

        // Act
        var (isValid, errorMessage) = request.Validate();

        // Assert
        isValid.Should().BeFalse();
        errorMessage.Should().Contain("每页大小");
    }

    /// <summary>
    /// 测试排序方向。
    /// </summary>
    [Test]
    public void Should_SetSortDirection()
    {
        // Arrange
        var request = new PaginatedRequest { SortDirection = SortDirection.Descending };

        // Assert
        request.SortDirection.Should().Be(SortDirection.Descending);
    }
}
