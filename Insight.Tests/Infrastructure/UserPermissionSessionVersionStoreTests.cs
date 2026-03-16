using FluentAssertions;
using Insight.Application.Modules.Auth.Events;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Events.Interfaces;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class UserPermissionSessionVersionStoreTests
{
    [Test]
    public async Task Should_ReturnExistingVersion_When_VersionCached()
    {
        var cache = new Mock<ICacheService>();
        cache.Setup(x => x.GetAsync<string>("permission-session-version:u-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync("v-cached");
        var publisher = new Mock<IEventPublisher>();
        var store = new UserPermissionSessionVersionStore(cache.Object, publisher.Object);

        var result = await store.GetOrCreateAsync("u-1", CancellationToken.None);

        result.Should().Be("v-cached");
        cache.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task Should_SetNewVersion_When_Refreshing()
    {
        var cache = new Mock<ICacheService>();
        var publisher = new Mock<IEventPublisher>();
        var store = new UserPermissionSessionVersionStore(cache.Object, publisher.Object);

        var result = await store.RefreshAsync("u-2", cancellationToken: CancellationToken.None);

        result.Should().NotBeNullOrWhiteSpace();
        cache.Verify(
            x => x.SetAsync(
                "permission-session-version:u-2",
                result,
                It.Is<TimeSpan?>(value => value.HasValue && value.Value.TotalDays == 7),
                It.IsAny<CancellationToken>()),
            Times.Once);
        publisher.Verify(
            x => x.PublishAsync(It.IsAny<UserSessionInvalidatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}


