using FluentAssertions;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;
using Insight.Tests.Shared;

namespace Insight.Tests.Pagination;

/// <summary>
/// 分页结果测试。
/// </summary>
[TestFixture]
public class PaginatedResultTests : TestBase
{
    /// <summary>
    /// 测试创建分页结果。
    /// </summary>
    [Test]
    public void Should_CreatePaginatedResult()
    {
        // Arrange
        var items = new List<string> { "Item 1", "Item 2", "Item 3" };

        // Act
        var result = new PaginatedResult<string>(items, 0, 10, 25);

        // Assert
        result.Items.Should().HaveCount(3);
        result.PageIndex.Should().Be(0);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(25);
    }

    /// <summary>
    /// 测试计算总页数。
    /// </summary>
    [Test]
    public void Should_CalculateTotalPages()
    {
        // Arrange
        var items = new List<int> { 1, 2, 3 };

        // Act
        var result = new PaginatedResult<int>(items, 0, 10, 25);

        // Assert
        result.TotalPages.Should().Be(3);
    }

    /// <summary>
    /// 测试是否有上一页。
    /// </summary>
    [Test]
    public void Should_HavePreviousPage_When_NotFirstPage()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 2, 10, 50);

        // Assert
        result.HasPreviousPage.Should().BeTrue();
    }

    /// <summary>
    /// 测试第一页没有上一页。
    /// </summary>
    [Test]
    public void Should_NotHavePreviousPage_When_FirstPage()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 0, 10, 50);

        // Assert
        result.HasPreviousPage.Should().BeFalse();
    }

    /// <summary>
    /// 测试是否有下一页。
    /// </summary>
    [Test]
    public void Should_HaveNextPage_When_NotLastPage()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 0, 10, 50);

        // Assert
        result.HasNextPage.Should().BeTrue();
    }

    /// <summary>
    /// 测试最后一页没有下一页。
    /// </summary>
    [Test]
    public void Should_NotHaveNextPage_When_LastPage()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 4, 10, 50);

        // Assert
        result.HasNextPage.Should().BeFalse();
    }

    /// <summary>
    /// 测试是否为第一页。
    /// </summary>
    [Test]
    public void Should_BeFirstPageWhenPageIndexIsZero()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 0, 10, 50);

        // Assert
        result.PageIndex.Should().Be(0);
        result.HasPreviousPage.Should().BeFalse();
    }

    /// <summary>
    /// 测试是否为最后一页。
    /// </summary>
    [Test]
    public void Should_BeLastPageWhenPageIndexEqualsLastPage()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 4, 10, 50);

        // Assert
        result.PageIndex.Should().Be(4);
        result.HasNextPage.Should().BeFalse();
    }

    /// <summary>
    /// 测试空结果集。
    /// </summary>
    [Test]
    public void Should_HandleEmptyItems()
    {
        // Arrange
        var items = new List<string>();

        // Act
        var result = new PaginatedResult<string>(items, 0, 10, 0);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    /// <summary>
    /// 测试使用Empty工厂方法。
    /// </summary>
    [Test]
    public void Should_CreateEmptyResult()
    {
        // Act
        var result = PaginatedResult<string>.Empty();

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.PageIndex.Should().Be(0);
        result.PageSize.Should().Be(0);
    }
}
