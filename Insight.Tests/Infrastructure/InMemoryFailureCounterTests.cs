using FluentAssertions;
using Insight.Infrastructure.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryFailureCounterTests
{
    [Test]
    public async Task Should_IncrementAndGetCount_When_KeyExists()
    {
        var counter = new InMemoryFailureCounter();

        var first = await counter.IncrementAsync("recover:1");
        var second = await counter.IncrementAsync("recover:1");
        var current = await counter.GetAsync("recover:1");

        first.Should().Be(1);
        second.Should().Be(2);
        current.Should().Be(2);
    }

    [Test]
    public async Task Should_ResetCount_When_ResetCalled()
    {
        var counter = new InMemoryFailureCounter();
        await counter.IncrementAsync("recover:2");

        await counter.ResetAsync("recover:2");
        var current = await counter.GetAsync("recover:2");

        current.Should().Be(0);
    }
}
