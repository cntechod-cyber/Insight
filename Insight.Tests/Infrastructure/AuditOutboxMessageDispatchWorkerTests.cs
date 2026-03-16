using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models.Outbox;
using Insight.Infrastructure.Modules.SystemManagement.Services.BackgroundJobs;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class AuditOutboxMessageDispatchWorkerTests
{
    [Test]
    public async Task Should_LogMessage_When_Dispatched()
    {
        var consumer = new Mock<IAuditOutboxMessageConsumer>();
        consumer.Setup(x => x.ConsumeAsync(It.IsAny<CancellationToken>()))
            .Returns(GetMessages());
        var logger = new Mock<ILogger<AuditOutboxMessageDispatchWorker>>();
        var worker = new AuditOutboxMessageDispatchWorker(consumer.Object, logger.Object);
        var method = typeof(AuditOutboxMessageDispatchWorker).GetMethod("ExecuteAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        var task = (Task)method!.Invoke(worker, new object[] { CancellationToken.None })!;
        await task;

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Audit outbox message dispatched")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static async IAsyncEnumerable<AuditOutboxMessage> GetMessages()
    {
        yield return new AuditOutboxMessage(1, "evt", "{}", DateTime.UtcNow);
        await Task.CompletedTask;
    }

}


