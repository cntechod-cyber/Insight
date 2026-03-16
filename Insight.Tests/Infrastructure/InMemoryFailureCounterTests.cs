using FluentAssertions;
using Insight.Infrastructure.Modules.SystemManagement.Services;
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

    [Test]
    public void Should_ThrowException_When_KeyInvalid()
    {
        var counter = new InMemoryFailureCounter();

        Func<Task> increment = () => counter.IncrementAsync(" ", CancellationToken.None);
        Func<Task> get = () => counter.GetAsync(" ", CancellationToken.None);
        Func<Task> reset = () => counter.ResetAsync(" ", CancellationToken.None);

        increment.Should().ThrowAsync<ArgumentException>();
        get.Should().ThrowAsync<ArgumentException>();
        reset.Should().ThrowAsync<ArgumentException>();
    }
}


