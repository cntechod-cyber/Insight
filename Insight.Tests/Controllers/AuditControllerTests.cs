using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Modules.AuditManagement.Models;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System.Text;

namespace Insight.Tests.Controllers;

[TestFixture]
public class AuditControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_RoleAuditsQueried()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetRoleAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetRoleAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                Array.Empty<AuditLogSummary>(),
                0,
                20,
                0));
        var controller = new AuditController(queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-audit-roles" }
            }
        };

        var result = await controller.GetRoleAuditsAsync(null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-audit-roles");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_PermissionAuditsQueried()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetPermissionAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetPermissionAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                Array.Empty<AuditLogSummary>(),
                0,
                20,
                0));
        var controller = new AuditController(queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-audit-perms" }
            }
        };

        var result = await controller.GetPermissionAuditsAsync(null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-audit-perms");
    }

    [Test]
    public async Task Should_ReturnCsvFile_When_PermissionAuditsExported()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetPermissionAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetPermissionAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        1,
                        1001,
                        "GrantRolePermissionCommand.Succeeded",
                        "{\"k\":1}",
                        DateTime.UtcNow,
                        "hash",
                        "prev",
                        "chain",
                        "sig",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = new AuditController(queryBus.Object);

        var result = await controller.ExportPermissionAuditsAsync(null, null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("text/csv");
        file.FileDownloadName.Should().Be("permission-audits.csv");
    }

    [Test]
    public async Task Should_ReturnCsvFile_When_RoleAuditsExported()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetRoleAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetRoleAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        2,
                        2001,
                        "CreateRoleCommand.Succeeded",
                        "{\"k\":2}",
                        DateTime.UtcNow,
                        "hash2",
                        "prev2",
                        "chain2",
                        "sig2",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = new AuditController(queryBus.Object);

        var result = await controller.ExportRoleAuditsAsync(null, null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("text/csv");
        file.FileDownloadName.Should().Be("role-audits.csv");
    }

    [Test]
    public async Task Should_ReturnCsvWithSelectedFields_When_FieldsSpecified()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetPermissionAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetPermissionAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        3,
                        3001,
                        "GrantRolePermissionCommand.Succeeded",
                        "{\"k\":3}",
                        new DateTime(2026, 03, 10, 5, 30, 0, DateTimeKind.Utc),
                        "hash3",
                        "prev3",
                        "chain3",
                        "sig3",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = new AuditController(queryBus.Object);

        var result = await controller.ExportPermissionAuditsAsync(null, null, null, null, null, null, "EventType,LoggedAtUtc", 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        string csv = Encoding.UTF8.GetString(file.FileContents).TrimStart('\uFEFF');
        string header = csv.Split('\n')[0].TrimEnd('\r');
        header.Should().Be("EventType,LoggedAtUtc");
    }
}
