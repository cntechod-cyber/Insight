using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

[TestFixture]
public class EnumerableExtensionsTests
{
    [Test]
    public void Should_DetectNullOrEmpty()
    {
        IEnumerable<int>? nullList = null;
        var empty = new List<int>();
        var list = new List<int> { 1 };

        nullList.IsNullOrEmpty().Should().BeTrue();
        empty.IsNullOrEmpty().Should().BeTrue();
        list.IsNullOrEmpty().Should().BeFalse();
    }

    [Test]
    public void Should_CheckHasItems()
    {
        IEnumerable<int>? nullList = null;
        var empty = new List<int>();
        var list = new List<int> { 1 };

        nullList.HasItems().Should().BeFalse();
        empty.HasItems().Should().BeFalse();
        list.HasItems().Should().BeTrue();
    }

    [Test]
    public void Should_CreatePaginatedList()
    {
        var list = Enumerable.Range(1, 10).ToList();

        var result = list.ToPaginatedList(1, 3);

        result.Items.Should().BeEquivalentTo(new[] { 4, 5, 6 });
        result.TotalCount.Should().Be(10);
        result.PageIndex.Should().Be(1);
    }

    [Test]
    public async Task Should_CreatePaginatedListAsync()
    {
        async IAsyncEnumerable<int> GetItems()
        {
            foreach (var item in Enumerable.Range(1, 5))
            {
                yield return item;
                await Task.Yield();
            }
        }

        var result = await GetItems().ToPaginatedListAsync(0, 2, CancellationToken.None);

        result.Items.Should().BeEquivalentTo(new[] { 1, 2 });
        result.TotalCount.Should().Be(5);
        result.PageSize.Should().Be(2);
    }

    [Test]
    public void Should_ExecuteForEach()
    {
        var list = new List<int> { 1, 2, 3 };
        var sum = 0;

        list.ForEach(item => sum += item);

        sum.Should().Be(6);
    }

    [Test]
    public async Task Should_ExecuteForEachAsync()
    {
        var list = new List<int> { 1, 2, 3 };
        var sum = 0;

        await list.ForEachAsync(item =>
        {
            sum += item;
            return Task.CompletedTask;
        });

        sum.Should().Be(6);
    }

    [Test]
    public void Should_GroupByCondition()
    {
        var list = new List<int> { 1, 2, 3, 4 };

        var result = list.GroupByCondition(item => item % 2 == 0);

        result[true].Should().BeEquivalentTo(new[] { 2, 4 });
        result[false].Should().BeEquivalentTo(new[] { 1, 3 });
    }

    [Test]
    public void Should_ReturnDefault_When_RandomOnEmpty()
    {
        var list = new List<int>();

        var result = list.Random();

        result.Should().Be(default(int));
    }

    [Test]
    public void Should_ReturnItem_When_RandomOnSingleItem()
    {
        var list = new List<int> { 42 };

        var result = list.Random();

        result.Should().Be(42);
    }

    [Test]
    public void Should_ReturnJoinedString()
    {
        var list = new List<int> { 1, 2, 3 };

        var result = list.ToCommaSeparatedString(";");

        result.Should().Be("1;2;3");
    }
}
