// @file hardware-guard-behavior-tests.cs
// @description 硬件保护行为单元测试。

using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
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
    public async Task Should_ThrowException_When_FingerprintIsEmpty()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object);
        var request = new HardwareRequest(string.Empty, true);

        var action = async () => await behavior.Handle(request, () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("HARDWARE_FINGERPRINT_REQUIRED");
    }

    [Test]
    public async Task Should_ThrowException_When_FingerprintFormatIsInvalid()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object);
        var request = new HardwareRequest("fingerprint$invalid", true);

        var action = async () => await behavior.Handle(request, () => Task.FromResult("ok"), CancellationToken.None);

        var exception = await action.Should().ThrowAsync<Insight.Application.Exceptions.ApplicationException>();
        exception.Which.ErrorCode.Should().Be("HARDWARE_FINGERPRINT_INVALID");
    }

    [Test]
    public async Task Should_InvokeNext_When_HardwareValidationDisabled()
    {
        var logger = new Mock<ILogger<HardwareGuardBehavior<HardwareRequest, string>>>();
        var behavior = new HardwareGuardBehavior<HardwareRequest, string>(logger.Object);
        var request = new HardwareRequest(string.Empty, false);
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
