using FluentAssertions;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryBloomFilterTests
{
    [Test]
    public void Should_ThrowException_When_SizeInvalid()
    {
        var action = () => new InMemoryBloomFilter(0, 1);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Should_ThrowException_When_HashCountInvalid()
    {
        var action = () => new InMemoryBloomFilter(8, 0);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Should_ReturnFalse_When_ValueNotAdded()
    {
        var filter = new InMemoryBloomFilter(64, 3);

        filter.MightContain("missing").Should().BeFalse();
    }

    [Test]
    public void Should_ReturnTrue_When_ValueAdded()
    {
        var filter = new InMemoryBloomFilter(64, 3);

        filter.Add("value-1");

        filter.MightContain("value-1").Should().BeTrue();
    }

    [Test]
    public void Should_IgnoreEmptyValues()
    {
        var filter = new InMemoryBloomFilter(64, 3);

        filter.Add(" ");

        filter.MightContain(" ").Should().BeFalse();
    }
}


