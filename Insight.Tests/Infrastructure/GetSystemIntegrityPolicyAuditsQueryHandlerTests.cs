using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Infrastructure.Modules.SystemManagement.Handlers;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetSystemIntegrityPolicyAuditsQueryHandlerTests
{
    [Test]
    public async Task Should_NormalizePagingArguments_When_QueryValuesOutOfRange()
    {
        IReadOnlyCollection<SystemIntegrityPolicyAuditEntry> entries =
        [
            new(new DateTime(2026, 3, 18, 1, 0, 0, DateTimeKind.Utc), "alice", "summary-1"),
            new(new DateTime(2026, 3, 18, 2, 0, 0, DateTimeKind.Utc), "bob", "summary-2")
        ];
        Mock<ISystemIntegrityPolicyAuditStore> auditStore = new();
        auditStore
            .Setup(item => item.GetRecent(1, 100, out It.Ref<int>.IsAny))
            .Returns((int page, int pageSize, out int totalCount) =>
            {
                totalCount = 7;
                return entries;
            });
        var handler = new GetSystemIntegrityPolicyAuditsQueryHandler(auditStore.Object);

        var result = await handler.HandleAsync(new GetSystemIntegrityPolicyAuditsQuery { Page = 0, PageSize = 1000 }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.PageIndex.Should().Be(0);
        result.Value.PageSize.Should().Be(100);
        result.Value.TotalCount.Should().Be(7);
        result.Value.Items.Should().BeEquivalentTo(entries);
        auditStore.Verify(item => item.GetRecent(1, 100, out It.Ref<int>.IsAny), Times.Once);
    }
}
