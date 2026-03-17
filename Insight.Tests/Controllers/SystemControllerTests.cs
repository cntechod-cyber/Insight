using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Modules.SystemManagement.Commands;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Models.Enums;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

/// <summary>
/// 系统控制器测试。
/// </summary>
[TestFixture]
public class SystemControllerTests
{
    /// <summary>
    /// 创建系统控制器。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    /// <param name="traceId">跟踪标识。</param>
    /// <returns>系统控制器。</returns>
    private static SystemController CreateController(Mock<ICommandBus> commandBus, Mock<IQueryBus> queryBus, string traceId = "trace-system")
    {
        var controller = new SystemController(commandBus.Object, queryBus.Object)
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
            .ReturnsAsync(Result<SystemRecoverResult>.Success(new SystemRecoverResult("op-1", "done", DateTime.UtcNow)));

        var controller = CreateController(commandBus, queryBus, "trace-system");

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
    public async Task Should_ReturnOkApiResponse_When_ProtectionModeQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetSystemProtectionStateQuery, SystemProtectionStateSnapshot>(
                It.IsAny<GetSystemProtectionStateQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionStateSnapshot(SystemProtectionMode.ReadOnlyDegraded, "watchdog heartbeat missing", DateTime.UtcNow));

        var controller = CreateController(commandBus, queryBus, "trace-system-protection");

        var result = await controller.GetProtectionModeAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-protection");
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

        var controller = CreateController(commandBus, queryBus, "trace-system-history");

        var result = await controller.GetProtectionHistoryAsync(20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-history");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RuntimeProtectionOverviewQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        RuntimeProtectionOverview overview = new(
            new SystemProtectionStateSnapshot(SystemProtectionMode.Normal, "normal", DateTime.UtcNow),
            Array.Empty<ModuleProtectionStateSnapshot>(),
            new PaginatedResult<RuntimeComponentHealthSnapshot>(Array.Empty<RuntimeComponentHealthSnapshot>(), 0, 10, 0),
            new PaginatedResult<RuntimeProtectionEventEntry>(Array.Empty<RuntimeProtectionEventEntry>(), 0, 10, 0),
            DateTime.UtcNow);
        queryBus.Setup(x => x.SendAsync<GetRuntimeProtectionOverviewQuery, RuntimeProtectionOverview>(
                It.IsAny<GetRuntimeProtectionOverviewQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(overview);

        var controller = CreateController(commandBus, queryBus, "trace-runtime-overview");

        var result = await controller.GetRuntimeProtectionOverviewAsync(new GetRuntimeProtectionOverviewQuery(), CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-runtime-overview");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_RuntimeProtectionEventsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IPaginatedResult<RuntimeProtectionEventEntry> events = new PaginatedResult<RuntimeProtectionEventEntry>(
            new[]
            {
                new RuntimeProtectionEventEntry(RuntimeProtectionEventKind.RecoverySucceeded, "RabbitMqPublishExecutor", "Platform", "kind=RebuildConnection; verified=True", DateTime.UtcNow)
            },
            0,
            10,
            1);
        queryBus.Setup(x => x.SendAsync<GetRuntimeProtectionEventsQuery, IPaginatedResult<RuntimeProtectionEventEntry>>(
                It.IsAny<GetRuntimeProtectionEventsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(events);

        var controller = CreateController(commandBus, queryBus, "trace-runtime-events");

        var result = await controller.GetRuntimeProtectionEventsAsync(new GetRuntimeProtectionEventsQuery(), CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-runtime-events");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_SecurityDetectionsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IPaginatedResult<SystemSecurityDetectionEntry> detections = new PaginatedResult<SystemSecurityDetectionEntry>(
            new[]
            {
                new SystemSecurityDetectionEntry("intrusion-detection", "abnormal_source_ip", "burst", "10.0.0.8", false, null, DateTime.UtcNow)
            },
            0,
            20,
            1);
        queryBus.Setup(x => x.SendAsync<GetSystemSecurityDetectionsQuery, IPaginatedResult<SystemSecurityDetectionEntry>>(
                It.IsAny<GetSystemSecurityDetectionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(detections);

        var controller = CreateController(commandBus, queryBus, "trace-security-detections");

        var result = await controller.GetSecurityDetectionsAsync(1, 20, "intrusion-detection", null, null, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-security-detections");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_IntegrityPolicyQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        SystemIntegrityPolicySnapshot snapshot = new(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SystemIntegrityMaintenanceWindow>(), DateTime.UtcNow, "admin");
        queryBus.Setup(x => x.SendAsync<GetSystemIntegrityPolicyQuery, SystemIntegrityPolicySnapshot>(
                It.IsAny<GetSystemIntegrityPolicyQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        var controller = CreateController(commandBus, queryBus, "trace-integrity-policy");

        var result = await controller.GetIntegrityPolicyAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-integrity-policy");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_IntegrityPolicyUpdated()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpdateSystemIntegrityPolicyCommand, SystemIntegrityPolicySnapshot>(
                It.IsAny<UpdateSystemIntegrityPolicyCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<SystemIntegrityPolicySnapshot>.Success(
                new SystemIntegrityPolicySnapshot(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SystemIntegrityMaintenanceWindow>(), DateTime.UtcNow, "admin")));

        var controller = CreateController(commandBus, queryBus, "trace-integrity-update");

        var result = await controller.UpdateIntegrityPolicyAsync(new UpdateSystemIntegrityPolicyCommand
        {
            UpdatedBy = "admin"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-integrity-update");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_IntegrityPolicyAuditsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IPaginatedResult<SystemIntegrityPolicyAuditEntry> audits = new PaginatedResult<SystemIntegrityPolicyAuditEntry>(
            new[] { new SystemIntegrityPolicyAuditEntry(DateTime.UtcNow, "admin", "config=+1, files=0, tables=0, windows=0") },
            0,
            10,
            1);
        queryBus.Setup(x => x.SendAsync<GetSystemIntegrityPolicyAuditsQuery, IPaginatedResult<SystemIntegrityPolicyAuditEntry>>(
                It.IsAny<GetSystemIntegrityPolicyAuditsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(audits);

        var controller = CreateController(commandBus, queryBus, "trace-integrity-audits");

        var result = await controller.GetIntegrityPolicyAuditsAsync(1, 10, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-integrity-audits");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_IntrusionPolicyQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IntrusionDetectionPolicySnapshot snapshot = new(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), DateTime.UtcNow, "admin");
        queryBus.Setup(x => x.SendAsync<GetIntrusionDetectionPolicyQuery, IntrusionDetectionPolicySnapshot>(
                It.IsAny<GetIntrusionDetectionPolicyQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        var controller = CreateController(commandBus, queryBus, "trace-intrusion-policy");

        var result = await controller.GetIntrusionPolicyAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-intrusion-policy");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_IntrusionPolicyUpdated()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpdateIntrusionDetectionPolicyCommand, IntrusionDetectionPolicySnapshot>(
                It.IsAny<UpdateIntrusionDetectionPolicyCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IntrusionDetectionPolicySnapshot>.Success(
                new IntrusionDetectionPolicySnapshot(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), DateTime.UtcNow, "admin")));

        var controller = CreateController(commandBus, queryBus, "trace-intrusion-update");

        var result = await controller.UpdateIntrusionPolicyAsync(new UpdateIntrusionDetectionPolicyCommand
        {
            UpdatedBy = "admin"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-intrusion-update");
    }
}
