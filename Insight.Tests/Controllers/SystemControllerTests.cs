using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Models.Enums;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers.Api;
using Insight.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class SystemControllerTests
{
    private static SystemController CreateController(Mock<ICommandBus> commandBus, Mock<IQueryBus> queryBus, Mock<IHardwareWatchdogStatusStore>? watchdogStore = null, string traceId = "trace-system")
    {
        var controller = new SystemController(commandBus.Object, queryBus.Object, (watchdogStore ?? new Mock<IHardwareWatchdogStatusStore>()).Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = traceId }
            }
        };

        return controller;
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RecoverSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RecoverSystemCommand, SystemRecoverResult>(
                It.IsAny<RecoverSystemCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemRecoverResult>.Success(
                new SystemRecoverResult("op-1", "done", DateTime.UtcNow)));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system");

        var result = await controller.RecoverAsync(new RecoverSystemRequest
        {
            AdminKey = "admin-key-001",
            RecoveryToken = "INSIGHT-RECOVER-KEY",
            IdempotencyKey = "idp-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_SystemStatusQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetSystemStatusQuery, SystemStatusSummary>(
                It.IsAny<GetSystemStatusQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemStatusSummary(1, 2, 3, 4, DateTime.UtcNow));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-status");

        var result = await controller.GetStatusAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-status");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareStatusQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(
                It.IsAny<GetServerHardwareStatusQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareStatusDto
            {
                Status = "Intact",
                HardwareFingerprint = "ABC123",
                RiskLevel = "Safe",
                IsHealthy = true
            });

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-hardware-status");

        var result = await controller.GetHardwareStatusAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-hardware-status");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareBaselineRebuilt()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RebuildServerHardwareBaselineCommand, ServerHardwareBaselineDto>(
                It.IsAny<RebuildServerHardwareBaselineCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ServerHardwareBaselineDto>.Success(new ServerHardwareBaselineDto
            {
                Exists = true,
                Baseline = new ServerHardwareSnapshot
                {
                    Fingerprint = "ABC123"
                }
            }));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-hardware-baseline");

        var result = await controller.RebuildHardwareBaselineAsync(new RebuildServerHardwareBaselineRequest
        {
            Reason = "manual baseline rebuild",
            ChangedBy = "admin",
            IdempotencyKey = "rebuild-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-hardware-baseline");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_ProtectionModeQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetSystemProtectionStateQuery, SystemProtectionStateSnapshot>(
                It.IsAny<GetSystemProtectionStateQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionStateSnapshot(
                SystemProtectionMode.ReadOnlyDegraded,
                "watchdog heartbeat missing",
                DateTime.UtcNow));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-protection");

        var result = await controller.GetProtectionModeAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-protection");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_EmergencyLockRequested()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<SetSystemProtectionModeCommand, SystemProtectionModeResult>(
                It.IsAny<SetSystemProtectionModeCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemProtectionModeResult>.Success(
                new SystemProtectionModeResult(
                    SystemProtectionMode.EmergencyLocked,
                    "intrusion detected",
                    DateTime.UtcNow,
                    "admin")));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-lock");

        var result = await controller.EmergencyLockAsync(new SystemProtectionModeRequest
        {
            Reason = "intrusion detected",
            ChangedBy = "admin"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-lock");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_ProtectionHistoryQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IReadOnlyCollection<SystemProtectionHistoryEntry> history = new[]
        {
            new SystemProtectionHistoryEntry(SystemProtectionMode.ReadOnlyDegraded, "watchdog heartbeat missing", "watchdog", DateTime.UtcNow)
        };
        queryBus.Setup(x => x.SendAsync<GetSystemProtectionHistoryQuery, IReadOnlyCollection<SystemProtectionHistoryEntry>>(
                It.IsAny<GetSystemProtectionHistoryQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(history);

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-history");

        var result = await controller.GetProtectionHistoryAsync(20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-history");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareProtectionSettingsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetHardwareProtectionSettingsQuery, HardwareProtectionSettingsSnapshot>(
                It.IsAny<GetHardwareProtectionSettingsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HardwareProtectionSettingsSnapshot
            {
                HardwareGuardEnabled = true,
                RuntimeFileIntegrityCheckEnabled = true
            });

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-settings");

        var result = await controller.GetHardwareProtectionSettingsAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-settings");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareProtectionSettingsUpdated()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpdateHardwareProtectionSettingsCommand, HardwareProtectionSettingsSnapshot>(
                It.IsAny<UpdateHardwareProtectionSettingsCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<HardwareProtectionSettingsSnapshot>.Success(new HardwareProtectionSettingsSnapshot
            {
                HardwareGuardEnabled = true,
                FileIntegrityEnabled = true,
                UpdatedBy = "admin"
            }));

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-settings-update");

        var result = await controller.UpdateHardwareProtectionSettingsAsync(new UpdateHardwareProtectionSettingsRequest
        {
            HardwareGuardEnabled = true,
            HardwareValidationEnabled = true,
            RuntimeFileIntegrityCheckEnabled = true,
            FailClosedOnCheckError = true,
            HardwareBaselineFilePath = "hardware-baseline.json",
            AutoInitializeHardwareBaseline = true,
            FileIntegrityEnabled = true,
            FailStartupOnIntegrityViolation = false,
            FileIntegrityBaselineFilePath = "integrity-baseline.json",
            FileIntegrityMaxReportedIssues = 10,
            HardwareWatchdogEnabled = true,
            HardwareWatchdogIntervalSeconds = 60,
            HardwareWatchdogMissedHeartbeatThreshold = 2,
            ChangedBy = "admin"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-settings-update");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_FileIntegrityStatusQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetFileIntegrityStatusQuery, FileIntegrityStatusDto>(
                It.IsAny<GetFileIntegrityStatusQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileIntegrityStatusDto
            {
                Enabled = true,
                IsValid = true,
                CheckedAtUtc = DateTime.UtcNow
            });

        var controller = CreateController(commandBus, queryBus, traceId: "trace-system-file-integrity");

        var result = await controller.GetFileIntegrityStatusAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-file-integrity");
    }

    [Test]
    public void Should_ReturnOkApiResponse_When_WatchdogStatusQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var watchdogStore = new Mock<IHardwareWatchdogStatusStore>();
        watchdogStore.Setup(x => x.GetCurrent()).Returns(new HardwareWatchdogStatusSnapshot
        {
            Enabled = true,
            CurrentConclusion = "Healthy",
            ExternalAuthorizationStatus = "NotConfigured"
        });

        var controller = CreateController(commandBus, queryBus, watchdogStore, "trace-system-watchdog");

        var result = controller.GetWatchdogStatus();

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-watchdog");
    }
}
