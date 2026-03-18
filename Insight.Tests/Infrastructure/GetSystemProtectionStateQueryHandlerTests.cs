using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Insight.Models.Enums;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetSystemProtectionStateQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnSnapshotFromStore_When_Queried()
    {
        SystemProtectionStateSnapshot snapshot = new(
            SystemProtectionMode.ReadOnlyDegraded,
            "manual switch",
            new DateTime(2026, 3, 18, 4, 0, 0, DateTimeKind.Utc));
        Mock<ISystemProtectionStateStore> stateStore = new();
        stateStore.Setup(item => item.GetCurrent()).Returns(snapshot);
        var handler = new GetSystemProtectionStateQueryHandler(stateStore.Object);

        var result = await handler.HandleAsync(new GetSystemProtectionStateQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(snapshot);
    }
}
