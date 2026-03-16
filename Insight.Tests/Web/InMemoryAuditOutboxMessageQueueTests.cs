using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Modules.SystemManagement.Services.Messaging;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class InMemoryAuditOutboxMessageQueueTests
{
    [Test]
    public async Task Should_ConsumePublishedMessage_When_MessageEnqueued()
    {
        InMemoryAuditOutboxMessageQueue queue = new();
        AuditOutboxMessage expected = new(1, "evt", "{\"v\":1}", DateTime.UtcNow);

        await queue.PublishAsync(expected, CancellationToken.None);

        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(2));
        await using IAsyncEnumerator<AuditOutboxMessage> enumerator = queue.ConsumeAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        bool moved = await enumerator.MoveNextAsync();

        moved.Should().BeTrue();
        enumerator.Current.Should().BeEquivalentTo(expected);
    }
}


