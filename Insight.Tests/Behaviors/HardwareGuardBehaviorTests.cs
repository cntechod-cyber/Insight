// @file hardware-guard-behavior-tests.cs
// @description 硬件保护行为单元测试。

using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 硬件保护行为测试。
/// </summary>
[TestFixture]
public class HardwareGuardBehaviorTests
{
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<TestRequest, string>>>();
        var behavior = new HardwareGuardBehavior<TestRequest, string>(logger.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Test]
    public async Task Should_InvokeDetector_When_HardwareValidationEnabled()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var detector = new Mock<IServerHardwareDetector>();
        var snapshot = new ServerHardwareSnapshot { Fingerprint = "A1B2C3" };
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe
        });
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object, detector.Object);
        var request = new HardwareRequest(true);

        var result = await behavior.Handle(request, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        detector.Verify(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()), Times.Once);
        detector.Verify(x => x.VerifyHardwareIntegrity(snapshot), Times.Once);
    }

    [Test]
    public async Task Should_ThrowException_When_HardwareIsCompromised()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var detector = new Mock<IServerHardwareDetector>();
        var snapshot = new ServerHardwareSnapshot { Fingerprint = "A1B2C3" };
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Compromised,
            RiskLevel = HardwareRiskLevel.High,
            AnomalyReason = "CPU"
        });
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object, detector.Object);
        var request = new HardwareRequest(true);

        var action = async () => await behavior.Handle(request, () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("SERVER_HARDWARE_COMPROMISED");
    }

    [Test]
    public async Task Should_InvokeNext_When_HardwareValidationDisabled()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object);
        var request = new HardwareRequest(false);
        var called = false;

        var result = await behavior.Handle(request, () =>
        {
            called = true;
            return Task.FromResult("ok");
        }, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }
}
