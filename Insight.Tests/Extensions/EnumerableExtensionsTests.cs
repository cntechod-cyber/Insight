using FluentAssertions;
using Insight.Shared.Extensions;
using NUnit.Framework;

namespace Insight.Tests.Extensions;

/// <summary>
/// EnumerableExtensions 集合扩展方法测试，验证各种集合操作的正确性。
/// </summary>
public class EnumerableExtensionsTests
{
    /// <summary>
    /// 测试判断集合是否为 null 或空应返回正确结果。
    /// 预期：null 或空集合返回 true，否则返回 false。
    /// </summary>
    [TestCase(null, true)]
    [TestCase(new int[] { }, true)]
    [TestCase(new int[] { 1, 2, 3 }, false)]
    public void IsNullOrEmpty_ShouldReturnCorrectResult(int[]? input, bool expected)
    {
        var result = input.IsNullOrEmpty();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试判断集合是否包含元素应返回正确结果。
    /// 预期：包含元素返回 true，否则返回 false。
    /// </summary>
    [TestCase(null, false)]
    [TestCase(new int[] { }, false)]
    [TestCase(new int[] { 1, 2, 3 }, true)]
    public void HasItems_ShouldReturnCorrectResult(int[]? input, bool expected)
    {
        var result = input.HasItems();
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试将集合转换为分页结果应返回正确的数据。
    /// 预期：返回包含正确页码、页大小和总数的结果。
    /// </summary>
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

    /// <summary>
    /// 测试对集合的每个元素执行操作应正确执行。
    /// 预期：所有元素都被访问并执行指定操作。
    /// </summary>
    [Test]
    public void ForEach_ShouldExecuteAction()
    {
        var source = new List<int> { 1, 2, 3 };
        var sum = 0;

        source.ForEach(x => sum += x);

        sum.Should().Be(6);
    }

    /// <summary>
    /// 测试异步对集合的每个元素执行操作应正确执行。
    /// 预期：所有元素都被异步访问并执行指定操作。
    /// </summary>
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

    /// <summary>
    /// 测试根据条件对集合进行分组应返回正确的结果。
    /// 预期：返回按条件分为两组的字典。
    /// </summary>
    [Test]
    public void GroupByCondition_ShouldReturnCorrectGroups()
    {
        var source = new List<int> { 1, 2, 3, 4, 5, 6 };
        var result = source.GroupByCondition(x => x % 2 == 0);

        result[true].Should().HaveCount(3);
        result[false].Should().HaveCount(3);
    }

    /// <summary>
    /// 测试将集合转换为逗号分隔的字符串应返回正确的结果。
    /// 预期：返回用逗号分隔的字符串。
    /// </summary>
    [Test]
    public void ToCommaSeparatedString_ShouldReturnCorrectString()
    {
        var source = new List<string> { "a", "b", "c" };
        var result = source.ToCommaSeparatedString();

        result.Should().Be("a,b,c");
    }

    /// <summary>
    /// 测试使用自定义分隔符将集合转换为字符串应返回正确的结果。
    /// 预期：返回用指定分隔符分隔的字符串。
    /// </summary>
    [Test]
    public void ToCommaSeparatedString_WithCustomSeparator_ShouldReturnCorrectString()
    {
        var source = new List<string> { "a", "b", "c" };
        var result = source.ToCommaSeparatedString("|");

        result.Should().Be("a|b|c");
    }

    [Test]
    public async Task ToPaginatedListAsync_ShouldReturnCorrectResult()
    {
        var source = GetAsyncEnumerable(Enumerable.Range(1, 20));

        var result = await source.ToPaginatedListAsync(1, 5, CancellationToken.None);

        result.Items.Should().Equal(6, 7, 8, 9, 10);
        result.TotalCount.Should().Be(20);
        result.PageIndex.Should().Be(1);
        result.TotalPages.Should().Be(4);
    }

    [Test]
    public void Random_ShouldReturnDefault_When_SourceIsEmpty()
    {
        var source = new List<int>();
        var result = source.Random();
        result.Should().Be(0);
    }

    [Test]
    public void Random_ShouldReturnOneOfItems_When_SourceHasValues()
    {
        var source = new List<int> { 11, 22, 33 };
        var result = source.Random();
        source.Should().Contain(result);
    }

    private static async IAsyncEnumerable<int> GetAsyncEnumerable(IEnumerable<int> values)
    {
        foreach (var value in values)
        {
            yield return value;
            await Task.Yield();
        }
    }
}
