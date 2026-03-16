using FluentAssertions;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryDistributedLockTests
{
    [Test]
    public async Task Should_AcquireLock_When_ResourceIsAvailable()
    {
        var distributedLock = new InMemoryDistributedLock();

        await using var handle = await distributedLock.AcquireAsync(
            "resource-1",
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        handle.IsAcquired.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnNotAcquired_When_ResourceIsLocked()
    {
        var distributedLock = new InMemoryDistributedLock();
        await using var firstHandle = await distributedLock.AcquireAsync(
            "resource-2",
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        await using var secondHandle = await distributedLock.AcquireAsync(
            "resource-2",
            TimeSpan.FromSeconds(10),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        firstHandle.IsAcquired.Should().BeTrue();
        secondHandle.IsAcquired.Should().BeFalse();
    }

    [Test]
    public void Should_ThrowException_When_ResourceInvalid()
    {
        var distributedLock = new InMemoryDistributedLock();

        Func<Task> action = () => distributedLock.AcquireAsync(
            " ",
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(10),
            CancellationToken.None);

        action.Should().ThrowAsync<ArgumentException>();
    }
}


