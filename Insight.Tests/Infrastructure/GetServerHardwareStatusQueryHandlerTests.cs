using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Messaging.Queries;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 服务器硬件状态查询处理器测试。
/// </summary>
[TestFixture]
public class GetServerHardwareStatusQueryHandlerTests
{
    [Test]
    public async Task Should_MapStatusFromIntegrityResult_When_QueryHandled()
    {
        var detector = new Mock<IServerHardwareDetector>();
        var logger = new Mock<ILogger<GetServerHardwareStatusQueryHandler>>();
        var snapshot = new ServerHardwareSnapshot
        {
            Fingerprint = "ABC123",
            CpuInfo = "Intel Xeon",
            MotherboardSerial = "MB-001",
            StorageDeviceSerial = "SSD-001",
            CapturedAt = DateTime.UtcNow
        };

        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe
        });

        var handler = new GetServerHardwareStatusQueryHandler(detector.Object, logger.Object);

        var result = await handler.HandleAsync(new GetServerHardwareStatusQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Status.Should().Be("Intact");
        result.Value.Status.Should().NotStartWith("Fingerprint:");
        result.Value.HardwareFingerprint.Should().Be("ABC123");
    }
}

