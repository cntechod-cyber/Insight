using FluentAssertions;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Application.Modules.SystemManagement.Queries;
using Insight.Models.Enums;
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

    /// <summary>
    /// 测试恢复成功时会返回成功响应。
    /// </summary>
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

    /// <summary>
    /// 测试查询保护模式时会返回成功响应。
    /// </summary>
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

        var controller = CreateController(commandBus, queryBus, "trace-system-protection");

        var result = await controller.GetProtectionModeAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-system-protection");
    }

    /// <summary>
    /// 测试请求紧急锁定时会返回成功响应。
    /// </summary>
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

        var controller = CreateController(commandBus, queryBus, "trace-system-lock");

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

    /// <summary>
    /// 测试查询保护历史时会返回成功响应。
    /// </summary>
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

    /// <summary>
    /// 测试查询系统安全检测事件时会返回成功响应。
    /// </summary>
    [Test]
    public async Task Should_ReturnOkApiResponse_When_SecurityDetectionsQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        IReadOnlyCollection<SystemSecurityDetectionEntry> detections = new[]
        {
            new SystemSecurityDetectionEntry("intrusion-detection", "abnormal_source_ip", "burst", "10.0.0.8", false, null, DateTime.UtcNow)
        };
        queryBus.Setup(x => x.SendAsync<GetSystemSecurityDetectionsQuery, IReadOnlyCollection<SystemSecurityDetectionEntry>>(
                It.IsAny<GetSystemSecurityDetectionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(detections);

        var controller = CreateController(commandBus, queryBus, "trace-security-detections");

        var result = await controller.GetSecurityDetectionsAsync(20, "intrusion-detection", CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-security-detections");
    }
}
