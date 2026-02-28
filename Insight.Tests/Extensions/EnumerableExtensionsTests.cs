using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

public class EnumerableExtensionsTests
{
    [TestCase(null, true)]
    [TestCase(new int[] { }, true)]
    [TestCase(new int[] { 1, 2, 3 }, false)]
    public void IsNullOrEmpty_ShouldReturnCorrectResult(int[]? input, bool expected)
    {
        var result = input.IsNullOrEmpty();
        result.Should().Be(expected);
    }

    [TestCase(null, false)]
    [TestCase(new int[] { }, false)]
    [TestCase(new int[] { 1, 2, 3 }, true)]
    public void HasItems_ShouldReturnCorrectResult(int[]? input, bool expected)
    {
        var result = input.HasItems();
        result.Should().Be(expected);
    }

    [Test]
    public void ToPaginatedList_ShouldReturnCorrectResult()
    {
        var source = Enumerable.Range(1, 100).ToList();
        var result = source.ToPaginatedList(0, 10);

        result.Items.Should().HaveCount(10);
        result.PageIndex.Should().Be(0);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(100);
        result.TotalPages.Should().Be(10);
    }

    [Test]
    public void ForEach_ShouldExecuteAction()
    {
        var source = new List<int> { 1, 2, 3 };
        var sum = 0;

        source.ForEach(x => sum += x);

        sum.Should().Be(6);
    }

    [Test]
    public async Task ForEachAsync_ShouldExecuteAsyncAction()
    {
        var source = new List<int> { 1, 2, 3 };
        var sum = 0;

        await source.ForEachAsync(async x =>
        {
            await Task.Yield();
            sum += x;
        });

        sum.Should().Be(6);
    }

    [Test]
    public void GroupByCondition_ShouldReturnCorrectGroups()
    {
        var source = new List<int> { 1, 2, 3, 4, 5, 6 };
        var result = source.GroupByCondition(x => x % 2 == 0);

        result[true].Should().HaveCount(3);
        result[false].Should().HaveCount(3);
    }

    [Test]
    public void ToCommaSeparatedString_ShouldReturnCorrectString()
    {
        var source = new List<string> { "a", "b", "c" };
        var result = source.ToCommaSeparatedString();

        result.Should().Be("a,b,c");
    }

    [Test]
    public void ToCommaSeparatedString_WithCustomSeparator_ShouldReturnCorrectString()
    {
        var source = new List<string> { "a", "b", "c" };
        var result = source.ToCommaSeparatedString("|");

        result.Should().Be("a|b|c");
    }
}
