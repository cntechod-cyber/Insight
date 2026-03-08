using FluentAssertions;
using Insight.Infrastructure.Services.EventHandlers;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Insight.Application.Models.Outbox;

namespace Insight.Tests.Web;

[TestFixture]
public class AuditOutboxPublishedEventHandlerTests
{
    [Test]
    public void Should_ThrowException_When_LoggerIsNull()
    {
        var action = () => new AuditOutboxPublishedEventHandler(null!);

        action.Should().Throw<ArgumentNullException>().WithParameterName("logger");
    }

    [Test]
    public async Task Should_LogInformation_When_EventHandled()
    {
        var logger = new Mock<ILogger<AuditOutboxPublishedEventHandler>>();
        var handler = new AuditOutboxPublishedEventHandler(logger.Object);
        var @event = new AuditOutboxPublishedEvent(12, "event-type", "payload", DateTime.UtcNow);

        await handler.HandleAsync(@event, CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Audit outbox published")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
