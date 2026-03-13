using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

[TestFixture]
public class LicenseEntitlementBehaviorTests
{
    [Test]
    public async Task Should_InvokeNext_When_CheckPassed()
    {
        var logger = new Mock<ILogger<LicenseEntitlementBehavior<IRequiredPermissionRequest, string>>>();
        var guard = new Mock<ILicenseEntitlementGuard>();
        guard.Setup(x => x.CheckAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LicenseEntitlementCheckResult(true, null, null));
        var request = new Mock<IRequiredPermissionRequest>();
        request.SetupGet(x => x.RequiredPermissions).Returns(new[] { "users.read" });
        var behavior = new LicenseEntitlementBehavior<IRequiredPermissionRequest, string>(logger.Object, guard.Object);

        var result = await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        guard.Verify(x => x.CheckAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_ThrowException_When_CheckFailed()
    {
        var logger = new Mock<ILogger<LicenseEntitlementBehavior<IRequiredPermissionRequest, string>>>();
        var guard = new Mock<ILicenseEntitlementGuard>();
        guard.Setup(x => x.CheckAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LicenseEntitlementCheckResult(false, "LICENSE_FEATURE_NOT_LICENSED", "denied"));
        var request = new Mock<IRequiredPermissionRequest>();
        request.SetupGet(x => x.RequiredPermissions).Returns(new[] { "users.export" });
        var behavior = new LicenseEntitlementBehavior<IRequiredPermissionRequest, string>(logger.Object, guard.Object);

        Func<Task> action = async () => await behavior.Handle(request.Object, () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("LICENSE_FEATURE_NOT_LICENSED");
    }
}
