using FluentAssertions;
using System.Runtime.Versioning;
using Insight.Application.Models;
using Insight.Infrastructure.Interfaces;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// Windows 服务器硬件检测器测试。
/// </summary>
[SupportedOSPlatform("windows")]
[TestFixture]
public class WindowsServerHardwareDetectorTests
{
    [Test]
    public void Should_InitializeBaseline_When_BaselineMissing_And_AutoInitializeEnabled()
    {
        Mock<ILogger<WindowsServerHardwareDetector>> logger = new();
        Mock<IServerHardwareBaselineStore> baselineStore = new();
        baselineStore.Setup(x => x.LoadBaseline()).Returns((ServerHardwareSnapshot?)null);
        var options = Options.Create(new HardwareIntegrityOptions
        {
            AutoInitializeBaseline = true,
            BaselineFilePath = "hardware-baseline.json"
        });
        var detector = new WindowsServerHardwareDetector(logger.Object, baselineStore.Object, options);
        var snapshot = CreateSnapshot();

        ServerHardwareIntegrityResult result = detector.VerifyHardwareIntegrity(snapshot);

        result.Status.Should().Be(HardwareStatusEnum.Intact);
        result.RiskLevel.Should().Be(HardwareRiskLevel.Safe);
        baselineStore.Verify(x => x.SaveBaseline(It.IsAny<ServerHardwareSnapshot>()), Times.Once);
    }

    [Test]
    public void Should_ReturnCompromised_When_MotherboardChanged()
    {
        Mock<ILogger<WindowsServerHardwareDetector>> logger = new();
        Mock<IServerHardwareBaselineStore> baselineStore = new();
        baselineStore.Setup(x => x.LoadBaseline()).Returns(CreateSnapshot());
        var options = Options.Create(new HardwareIntegrityOptions());
        var detector = new WindowsServerHardwareDetector(logger.Object, baselineStore.Object, options);
        ServerHardwareSnapshot current = CreateSnapshot();
        current.MotherboardSerial = "MB-002";

        ServerHardwareIntegrityResult result = detector.VerifyHardwareIntegrity(current);

        result.Status.Should().Be(HardwareStatusEnum.Compromised);
        result.RiskLevel.Should().Be(HardwareRiskLevel.High);
        result.ChangedComponents.Should().Contain("Motherboard");
    }

    [Test]
    public void Should_ReturnCritical_When_MultipleCriticalComponentsChanged()
    {
        Mock<ILogger<WindowsServerHardwareDetector>> logger = new();
        Mock<IServerHardwareBaselineStore> baselineStore = new();
        baselineStore.Setup(x => x.LoadBaseline()).Returns(CreateSnapshot());
        var options = Options.Create(new HardwareIntegrityOptions());
        var detector = new WindowsServerHardwareDetector(logger.Object, baselineStore.Object, options);
        ServerHardwareSnapshot current = CreateSnapshot();
        current.MotherboardSerial = "MB-002";
        current.StorageDeviceSerial = "DISK-002";

        ServerHardwareIntegrityResult result = detector.VerifyHardwareIntegrity(current);

        result.Status.Should().Be(HardwareStatusEnum.Critical);
        result.RiskLevel.Should().Be(HardwareRiskLevel.Critical);
        result.ChangedComponents.Should().Contain("Motherboard");
        result.ChangedComponents.Should().Contain("Storage");
    }

    [Test]
    public void Should_ReturnIntactWithMediumRisk_When_OnlyFirmwareChanged()
    {
        Mock<ILogger<WindowsServerHardwareDetector>> logger = new();
        Mock<IServerHardwareBaselineStore> baselineStore = new();
        baselineStore.Setup(x => x.LoadBaseline()).Returns(CreateSnapshot());
        var options = Options.Create(new HardwareIntegrityOptions());
        var detector = new WindowsServerHardwareDetector(logger.Object, baselineStore.Object, options);
        ServerHardwareSnapshot current = CreateSnapshot();
        current.FirmwareVersion = "BIOS-002";

        ServerHardwareIntegrityResult result = detector.VerifyHardwareIntegrity(current);

        result.Status.Should().Be(HardwareStatusEnum.Intact);
        result.RiskLevel.Should().Be(HardwareRiskLevel.Medium);
        result.ChangedComponents.Should().Contain("Firmware");
    }

    /// <summary>
    /// 构造硬件快照测试数据。
    /// </summary>
    /// <returns>测试硬件快照。</returns>
    private static ServerHardwareSnapshot CreateSnapshot()
    {
        return new ServerHardwareSnapshot
        {
            CpuInfo = "CPU-001",
            MotherboardSerial = "MB-001",
            StorageDeviceSerial = "DISK-001",
            NicMacAddress = "AA-BB-CC-DD-EE-FF",
            OsVersionInfo = "Windows Server 2025",
            SystemUuid = "UUID-001",
            FirmwareVersion = "BIOS-001",
            CapturedAt = DateTime.UtcNow,
            Fingerprint = "ABCDEF0123456789"
        };
    }
}