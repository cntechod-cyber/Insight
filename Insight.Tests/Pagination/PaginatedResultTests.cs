using FluentAssertions;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;

namespace Insight.Tests.Pagination;

/// <summary>
/// PaginatedResult 分页结果测试，验证分页信息计算逻辑。
/// </summary>
public class PaginatedResultTests
{
    /// <summary>
    /// 测试构造分页结果应返回正确的分页信息。
    /// </summary>
    [Test]
    public void Constructor_ShouldCalculatePaginationState()
    {
        var items = new[] { 1, 2, 3 };

        var result = new PaginatedResult<int>(items, 1, 2, 5);

        result.Items.Should().BeEquivalentTo(items);
        result.PageIndex.Should().Be(1);
        result.PageSize.Should().Be(2);
        result.TotalCount.Should().Be(5);
        result.TotalPages.Should().Be(3);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeTrue();
    }

    /// <summary>
    /// 测试空分页结果应返回空数据与默认值。
    /// </summary>
    [Test]
    public void Empty_ShouldReturnEmptyResult()
    {
        var result = PaginatedResult<string>.Empty();

        result.Items.Should().BeEmpty();
        result.PageIndex.Should().Be(0);
        result.PageSize.Should().Be(0);
        result.TotalCount.Should().Be(0);
    }
}
