using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetIntrusionDetectionPolicyQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnSnapshotFromStore_When_Queried()
    {
        IntrusionDetectionPolicySnapshot snapshot = new(
            new[] { "10.0.0.1" },
            new[] { "scanner-token" },
            new[] { "/health", "/ready" },
            new DateTime(2026, 3, 18, 6, 0, 0, DateTimeKind.Utc),
            "security-team");
        Mock<IIntrusionDetectionPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent()).Returns(snapshot);
        var handler = new GetIntrusionDetectionPolicyQueryHandler(policyStore.Object);

        var result = await handler.HandleAsync(new GetIntrusionDetectionPolicyQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(snapshot);
    }
}
