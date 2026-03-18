using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Commands;
using Insight.Application.Modules.FeatureFlags.Interfaces;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Infrastructure.Modules.FeatureFlags.Handlers;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class FeatureFlagCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnFail_When_CreateFeatureFlagNameMissing()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        var handler = new CreateFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object);

        var result = await handler.HandleAsync(new CreateFeatureFlagCommand
        {
            FlagName = " ",
            Enabled = true
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("FEATURE_FLAG_REQUIRED");
        featureFlagService.Verify(
            item => item.CreateAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task Should_ReturnCreatedFeatureFlag_When_CreateSucceeds()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        Mock<ITimeProvider> timeProvider = new();
        DateTime utcNow = new(2026, 3, 18, 14, 0, 0, DateTimeKind.Utc);
        timeProvider.SetupGet(item => item.UtcNow).Returns(utcNow);
        featureFlagService
            .Setup(item => item.CreateAsync("feature-a", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = new CreateFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object, timeProvider.Object);

        var result = await handler.HandleAsync(new CreateFeatureFlagCommand
        {
            FlagName = "  feature-a  ",
            Enabled = true
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new FeatureFlagValue("feature-a", true, utcNow));
    }

    [Test]
    public async Task Should_ReturnFail_When_UpdateFeatureFlagMissing()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        featureFlagService
            .Setup(item => item.UpdateAsync("feature-b", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)null);
        var handler = new UpdateFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object);

        var result = await handler.HandleAsync(new UpdateFeatureFlagCommand
        {
            FlagName = " feature-b ",
            Enabled = false
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("FEATURE_FLAG_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnUpdatedFeatureFlag_When_UpdateSucceeds()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        Mock<ITimeProvider> timeProvider = new();
        DateTime utcNow = new(2026, 3, 18, 14, 30, 0, DateTimeKind.Utc);
        timeProvider.SetupGet(item => item.UtcNow).Returns(utcNow);
        featureFlagService
            .Setup(item => item.UpdateAsync("feature-c", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var handler = new UpdateFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object, timeProvider.Object);

        var result = await handler.HandleAsync(new UpdateFeatureFlagCommand
        {
            FlagName = "feature-c",
            Enabled = false
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new FeatureFlagValue("feature-c", false, utcNow));
    }

    [Test]
    public async Task Should_ReturnFail_When_DeleteFeatureFlagNameMissing()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        var handler = new DeleteFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object);

        var result = await handler.HandleAsync(new DeleteFeatureFlagCommand
        {
            FlagName = string.Empty
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("FEATURE_FLAG_REQUIRED");
        featureFlagService.Verify(
            item => item.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task Should_ReturnSuccess_When_DeleteSucceeds()
    {
        Mock<IFeatureFlagService> featureFlagService = new();
        Mock<IUnitOfWork> unitOfWork = new();
        featureFlagService
            .Setup(item => item.DeleteAsync("feature-d", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = new DeleteFeatureFlagCommandHandler(featureFlagService.Object, unitOfWork.Object);

        var result = await handler.HandleAsync(new DeleteFeatureFlagCommand
        {
            FlagName = " feature-d "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
    }
}
