using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.AuditManagement.Models;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.AuditManagement.Controllers.Api;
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
    public async Task Should_ReturnOkApiResponse_When_LoginAuditsQueried()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetLoginAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetLoginAuditLogsQuery>(),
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
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-audit-logins" }
            }
        };

        var result = await controller.GetLoginAuditsAsync(null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-audit-logins");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_OperationAuditsQueried()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetOperationAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetOperationAuditLogsQuery>(),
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
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-audit-operations" }
            }
        };

        var result = await controller.GetOperationAuditsAsync(null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-audit-operations");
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
    public async Task Should_ReturnCsvFile_When_LoginAuditsExported()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetLoginAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetLoginAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        9,
                        9001,
                        "LoginUserCommand.Succeeded",
                        "{\"k\":9}",
                        DateTime.UtcNow,
                        "hash9",
                        "prev9",
                        "chain9",
                        "sig9",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = new AuditController(queryBus.Object);

        var result = await controller.ExportLoginAuditsAsync(null, null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("text/csv");
        file.FileDownloadName.Should().Be("login-audits.csv");
    }

    [Test]
    public async Task Should_ReturnCsvFile_When_OperationAuditsExported()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetOperationAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetOperationAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        11,
                        11001,
                        "CreateUserCommand.Succeeded",
                        "{\"k\":11}",
                        DateTime.UtcNow,
                        "hash11",
                        "prev11",
                        "chain11",
                        "sig11",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = new AuditController(queryBus.Object);

        var result = await controller.ExportOperationAuditsAsync(null, null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("text/csv");
        file.FileDownloadName.Should().Be("operation-audits.csv");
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

    [Test]
    public async Task Should_ReturnExcelFile_When_LoginAuditsExportedWithExcelFormat()
    {
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetLoginAuditLogsQuery, IPaginatedResult<AuditLogSummary>>(
                It.IsAny<GetLoginAuditLogsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<AuditLogSummary>(
                new[]
                {
                    new AuditLogSummary(
                        10,
                        10001,
                        "LoginUserCommand.Succeeded",
                        "{\"k\":10}",
                        DateTime.UtcNow,
                        "hash10",
                        "prev10",
                        "chain10",
                        "sig10",
                        "SHA256")
                },
                0,
                20,
                1));
        var controller = CreateController(queryBus.Object, "?format=excel");

        var result = await controller.ExportLoginAuditsAsync(null, null, null, null, null, null, null, 1, 20, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("application/vnd.ms-excel");
        file.FileDownloadName.Should().Be("login-audits.xls");
        string xml = Encoding.UTF8.GetString(file.FileContents);
        xml.Should().Contain("<Workbook");
        xml.Should().Contain("LoginAudits");
    }

    private static AuditController CreateController(IQueryBus queryBus, string? queryString = null)
    {
        var httpContext = new DefaultHttpContext();
        if (!string.IsNullOrWhiteSpace(queryString))
        {
            httpContext.Request.QueryString = new QueryString(queryString);
        }

        return new AuditController(queryBus)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }
}


