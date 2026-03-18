using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetSystemIntegrityPolicyQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnSnapshotFromStore_When_Queried()
    {
        SystemIntegrityPolicySnapshot snapshot = new(
            new[] { "appsettings.json" },
            new[] { "/opt/insight/config.json" },
            new[] { "UserAccounts" },
            Array.Empty<SystemIntegrityMaintenanceWindow>(),
            new DateTime(2026, 3, 18, 5, 0, 0, DateTimeKind.Utc),
            "security-team");
        Mock<ISystemIntegrityPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent()).Returns(snapshot);
        var handler = new GetSystemIntegrityPolicyQueryHandler(policyStore.Object);

        var result = await handler.HandleAsync(new GetSystemIntegrityPolicyQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(snapshot);
    }
}
