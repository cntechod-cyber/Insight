using FluentAssertions;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class InMemoryDistributedLockHandleTests
{
    [Test]
    public async Task Should_ReleaseSemaphore_When_Acquired()
    {
        var semaphore = new SemaphoreSlim(0, 1);
        await using var handle = new InMemoryDistributedLockHandle(semaphore, true);

        await handle.DisposeAsync();

        semaphore.CurrentCount.Should().Be(1);
    }

    [Test]
    public async Task Should_NotReleaseSemaphore_When_NotAcquired()
    {
        var semaphore = new SemaphoreSlim(0, 1);
        await using var handle = new InMemoryDistributedLockHandle(semaphore, false);

        await handle.DisposeAsync();

        semaphore.CurrentCount.Should().Be(0);
    }
}


