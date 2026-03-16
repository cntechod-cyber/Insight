// @file hardware-guard-behavior-tests.cs
// @description 硬件保护行为单元测试。

using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Models.Integrity;
using Insight.Application.Modules.Auth.Commands;
using Insight.Models.Enums;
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
        var settingsStore = new Mock<IHardwareProtectionSettingsStore>();
        var snapshot = new ServerHardwareSnapshot { Fingerprint = "A1B2C3" };
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe
        });
        settingsStore.Setup(x => x.GetCurrent()).Returns(new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = false,
            FailClosedOnCheckError = true
        });
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object, detector.Object, null, null, settingsStore.Object);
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
        var settingsStore = new Mock<IHardwareProtectionSettingsStore>();
        var snapshot = new ServerHardwareSnapshot { Fingerprint = "A1B2C3" };
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Compromised,
            RiskLevel = HardwareRiskLevel.High,
            AnomalyReason = "CPU"
        });
        settingsStore.Setup(x => x.GetCurrent()).Returns(new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = false,
            FailClosedOnCheckError = true
        });
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object, detector.Object, null, null, settingsStore.Object);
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

    [Test]
    public async Task Should_ThrowException_When_RuntimeFileIntegrityIsInvalid()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var detector = new Mock<IServerHardwareDetector>();
        var checker = new Mock<IFileIntegrityChecker>();
        var settingsStore = new Mock<IHardwareProtectionSettingsStore>();
        checker.Setup(x => x.CheckAsync(It.IsAny<CancellationToken>())).ReturnsAsync(FileIntegrityCheckResult.Invalid(new[]
        {
            new FileIntegrityIssue("appsettings.json", "sha256 mismatch")
        }));
        settingsStore.Setup(x => x.GetCurrent()).Returns(new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = true,
            FailClosedOnCheckError = true
        });
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object, detector.Object, null, checker.Object, settingsStore.Object);

        Func<Task> action = async () => await behavior.Handle(new HardwareRequest(true), () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("SERVER_FILE_INTEGRITY_INVALID");
        detector.Verify(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Should_AllowProtectionRemediationCommand_When_SystemIsEmergencyLocked()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<UpdateHardwareProtectionSettingsCommand, string>>>();
        var stateStore = new Mock<ISystemProtectionStateStore>();
        stateStore.Setup(x => x.GetCurrent()).Returns(new SystemProtectionStateSnapshot(SystemProtectionMode.EmergencyLocked, "intrusion detected", DateTime.UtcNow));
        var behavior = new HardwareGuardBehavior<UpdateHardwareProtectionSettingsCommand, string>(logger.Object, null, stateStore.Object);
        bool called = false;

        string result = await behavior.Handle(new UpdateHardwareProtectionSettingsCommand(), () =>
        {
            called = true;
            return Task.FromResult("ok");
        }, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Test]
    public async Task Should_SkipHardwareValidation_When_RecoverSystemCommandHandled()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<RecoverSystemCommand, string>>>();
        var detector = new Mock<IServerHardwareDetector>();
        var settingsStore = new Mock<IHardwareProtectionSettingsStore>();
        settingsStore.Setup(x => x.GetCurrent()).Returns(new HardwareProtectionSettingsSnapshot
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = false,
            FailClosedOnCheckError = true
        });
        var behavior = new HardwareGuardBehavior<RecoverSystemCommand, string>(logger.Object, detector.Object, null, null, settingsStore.Object);

        string result = await behavior.Handle(new RecoverSystemCommand
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "recover-token-001",
            IdempotencyKey = "idp-recover-1"
        }, () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        detector.Verify(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Should_AllowLoginCommand_When_SystemIsEmergencyLocked()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<LoginUserCommand, string>>>();
        var stateStore = new Mock<ISystemProtectionStateStore>();
        stateStore.Setup(x => x.GetCurrent()).Returns(new SystemProtectionStateSnapshot(SystemProtectionMode.EmergencyLocked, "watchdog triggered", DateTime.UtcNow));
        var behavior = new HardwareGuardBehavior<LoginUserCommand, string>(logger.Object, null, stateStore.Object);
        bool called = false;

        string result = await behavior.Handle(new LoginUserCommand
        {
            UserId = "admin",
            Password = "Admin@2026"
        }, () =>
        {
            called = true;
            return Task.FromResult("ok");
        }, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }
}
