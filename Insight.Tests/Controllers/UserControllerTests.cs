using FluentAssertions;
using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Shared.Results.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System.Text;

namespace Insight.Tests.Controllers;

[TestFixture]
public class UserControllerTests
{
    [Test]
    public async Task Should_ReturnOkApiResponse_When_CreateUserSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<CreateUserCommand, UserSummary>(
                It.IsAny<CreateUserCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserSummary>.Success(
                new UserSummary("u-001", "测试用户", "u001@test.local", "Active", new[] { "admin" }, DateTime.UtcNow)));

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-create" }
            }
        };

        var result = await controller.CreateAsync(new CreateUserRequest
        {
            UserId = "u-001",
            DisplayName = "测试用户",
            Email = "u001@test.local",
            Roles = new[] { "admin" }
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-create");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_CreateUserFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<CreateUserCommand, UserSummary>(
                It.IsAny<CreateUserCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserSummary>.Fail("create failed", "USER_ID_CONFLICT"));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-create-fail" }
            }
        };

        var result = await controller.CreateAsync(new CreateUserRequest
        {
            UserId = "u-001",
            DisplayName = "测试用户",
            Email = "u001@test.local",
            Roles = new[] { "admin" }
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_ID_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_UserDoesNotExist()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserByUserIdQuery, UserSummary>(
                It.IsAny<GetUserByUserIdQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserSummary?)null);

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-get" }
            }
        };

        var result = await controller.GetByUserIdAsync("u-none", CancellationToken.None);

        var notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        var response = notFoundResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.TraceId.Should().Be("trace-user-get");
    }

    [Test]
    public async Task Should_ReturnOk_When_UserExists()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserByUserIdQuery, UserSummary>(
                It.IsAny<GetUserByUserIdQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserSummary("u-100", "用户", "u100@test.local", "Active", new[] { "user" }, DateTime.UtcNow));

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-ok" }
            }
        };

        var result = await controller.GetByUserIdAsync("u-100", CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-ok");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_UserListQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-200", "列表用户", "u200@test.local", "Active", new[] { "user" }, DateTime.UtcNow)
            });

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-list" }
            }
        };

        var result = await controller.GetListAsync(true, null, null, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-user-list");
    }

    [Test]
    public async Task Should_ReturnExcelFile_When_UsersExportedWithExcelFormat()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-300", "导出用户", "u300@test.local", "Active", new[] { "user" }, DateTime.UtcNow)
            });

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export",
                    Request = { QueryString = new QueryString("?format=excel") }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("application/vnd.ms-excel");
        file.FileDownloadName.Should().Be("users.xls");
        string xml = Encoding.UTF8.GetString(file.FileContents);
        xml.Should().Contain("<Workbook");
        xml.Should().Contain("Users");
    }

    [Test]
    public async Task Should_ReturnCsvFile_When_UsersExportedWithDefaultFormat()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-301", "导出,用户", "u301@test.local", "Active", new[] { "user", "auditor" }, DateTime.UtcNow)
            });

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export-csv",
                    Request = { QueryString = QueryString.Empty }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("text/csv");
        file.FileDownloadName.Should().Be("users.csv");
        byte[] preamble = Encoding.UTF8.GetPreamble();
        file.FileContents.Take(preamble.Length).Should().Equal(preamble);
        string csv = Encoding.UTF8.GetString(file.FileContents);
        csv.Should().Contain("UserId,DisplayName,Email,Status,Roles,CreatedAtUtc");
        csv.Should().Contain("\"导出,用户\"");
    }

    [Test]
    public async Task Should_ImportUsersFromExcel_When_FileProvided()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        ImportUsersCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(
                It.IsAny<ImportUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<ImportUsersCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<IReadOnlyCollection<UserSummary>>.Success(Array.Empty<UserSummary>()));

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-excel" }
            }
        };

        string xml = "<?xml version=\"1.0\"?>" +
                     "<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" " +
                     "xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">" +
                     "<Worksheet ss:Name=\"Users\"><Table>" +
                     "<Row>" +
                     "<Cell><Data ss:Type=\"String\">UserId</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">DisplayName</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">Email</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">Roles</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">PhoneNumber</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">DepartmentId</Data></Cell>" +
                     "</Row>" +
                     "<Row>" +
                     "<Cell><Data ss:Type=\"String\">u-900</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">导入用户</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">u900@test.local</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">admin|auditor</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">13800000000</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">10</Data></Cell>" +
                     "</Row>" +
                     "</Table></Worksheet></Workbook>";
        byte[] bytes = Encoding.UTF8.GetBytes(xml);
        await using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "users.xls");

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest
        {
            File = file
        }, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<ApiResponse>();
        captured.Should().NotBeNull();
        captured!.Users.Should().ContainSingle();
        var imported = captured.Users.First();
        imported.UserId.Should().Be("u-900");
        imported.DisplayName.Should().Be("导入用户");
        imported.Email.Should().Be("u900@test.local");
        imported.Roles.Should().BeEquivalentTo("admin", "auditor");
        imported.PhoneNumber.Should().Be("13800000000");
        imported.DepartmentId.Should().Be(10);
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportExcelFileMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-missing" }
            }
        };

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest(), CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("IMPORT_FILE_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportExcelHeaderInvalid()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-header" }
            }
        };

        string xml = "<?xml version=\"1.0\"?>" +
                     "<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">" +
                     "<Worksheet ss:Name=\"Users\"><Table>" +
                     "<Row><Cell><Data ss:Type=\"String\">WrongHeader</Data></Cell></Row>" +
                     "<Row><Cell><Data ss:Type=\"String\">value</Data></Cell></Row>" +
                     "</Table></Worksheet></Workbook>";
        byte[] bytes = Encoding.UTF8.GetBytes(xml);
        await using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "users.xls");

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest { File = file }, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_IMPORT_HEADERS_INVALID");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportExcelRowsInvalid()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-row" }
            }
        };

        string xml = "<?xml version=\"1.0\"?>" +
                     "<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">" +
                     "<Worksheet ss:Name=\"Users\"><Table>" +
                     "<Row>" +
                     "<Cell><Data ss:Type=\"String\">UserId</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">DisplayName</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">Email</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">DepartmentId</Data></Cell>" +
                     "</Row>" +
                     "<Row>" +
                     "<Cell><Data ss:Type=\"String\">u-901</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">测试用户</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">u901@test.local</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">invalid</Data></Cell>" +
                     "</Row>" +
                     "</Table></Worksheet></Workbook>";
        byte[] bytes = Encoding.UTF8.GetBytes(xml);
        await using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "users.xls");

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest { File = file }, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_IMPORT_ROWS_INVALID");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportExcelContainsNoUsers()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-empty" }
            }
        };

        string xml = "<?xml version=\"1.0\"?>" +
                     "<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">" +
                     "<Worksheet ss:Name=\"Users\"><Table>" +
                     "<Row>" +
                     "<Cell><Data ss:Type=\"String\">UserId</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">DisplayName</Data></Cell>" +
                     "<Cell><Data ss:Type=\"String\">Email</Data></Cell>" +
                     "</Row>" +
                     "</Table></Worksheet></Workbook>";
        byte[] bytes = Encoding.UTF8.GetBytes(xml);
        await using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "users.xls");

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest { File = file }, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_IMPORT_EMPTY");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportExcelFileInvalid()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-invalid" }
            }
        };

        byte[] bytes = Encoding.UTF8.GetBytes("not-a-valid-excel-xml");
        await using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "users.xls");

        var result = await controller.ImportExcelAsync(new ImportUsersExcelRequest { File = file }, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("IMPORT_FILE_INVALID");
    }

    [Test]
    public async Task Should_DisableUser_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        DisableUserCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<DisableUserCommand, UserSummary>(
                It.IsAny<DisableUserCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<DisableUserCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<UserSummary>.Success(
                new UserSummary("u-901", "禁用用户", "u901@test.local", "Disabled", Array.Empty<string>(), DateTime.UtcNow)));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-disable" }
            }
        };

        var result = await controller.DisableAsync("u-901", CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.UserId.Should().Be("u-901");
    }

    [Test]
    public async Task Should_DeleteUser_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        DeleteUserCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<DeleteUserCommand, UserSummary>(
                It.IsAny<DeleteUserCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<DeleteUserCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<UserSummary>.Success(
                new UserSummary("u-902", "删除用户", "u902@test.local", "Deleted", Array.Empty<string>(), DateTime.UtcNow)));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-delete" }
            }
        };

        var result = await controller.DeleteAsync("u-902", CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.UserId.Should().Be("u-902");
    }

    [Test]
    public async Task Should_ImportUsers_When_RequestProvided()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        ImportUsersCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(
                It.IsAny<ImportUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<ImportUsersCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<IReadOnlyCollection<UserSummary>>.Success(Array.Empty<UserSummary>()));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import" }
            }
        };

        var result = await controller.ImportAsync(new ImportUsersRequest
        {
            Users = new[]
            {
                new ImportUserItemRequest
                {
                    UserId = "u-903",
                    DisplayName = "批量导入",
                    Email = "u903@test.local",
                    Roles = new[] { "admin" },
                    PhoneNumber = "13900000000",
                    AvatarUrl = "http://avatar.local/1",
                    DepartmentId = 12,
                    Password = "pass"
                }
            }
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Users.Should().ContainSingle();
        captured.Users.First().UserId.Should().Be("u-903");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_UpdateUserFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<UpdateUserCommand, UserSummary>(
                It.IsAny<UpdateUserCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserSummary>.Fail("update user failed", "USER_NOT_FOUND"));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-update-failed" }
            }
        };

        var result = await controller.UpdateAsync("u-none", new UpdateUserRequest
        {
            DisplayName = "不存在用户"
        }, CancellationToken.None);

        var badRequest = result.Should().BeOfType<ObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(400);
        var response = badRequest.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_NOT_FOUND");
    }

    [Test]
    public async Task Should_UnassignRole_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        UnassignUserRoleCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<UnassignUserRoleCommand, UserSummary>(
                It.IsAny<UnassignUserRoleCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<UnassignUserRoleCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<UserSummary>.Success(
                new UserSummary("u-904", "解绑用户", "u904@test.local", "Active", new[] { "admin" }, DateTime.UtcNow)));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-unassign" }
            }
        };

        var result = await controller.UnassignRoleAsync("u-904", new UnassignUserRoleRequest
        {
            RoleName = "operator"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.UserId.Should().Be("u-904");
        captured.RoleName.Should().Be("operator");
    }

    [Test]
    public async Task Should_BatchEnableAndDisableUsers_When_RequestProvided()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        BatchEnableUsersCommand? enableCommand = null;
        BatchDisableUsersCommand? disableCommand = null;
        commandBus.Setup(x => x.SendAsync<BatchEnableUsersCommand, int>(
                It.IsAny<BatchEnableUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BatchEnableUsersCommand, CancellationToken>((command, _) => enableCommand = command)
            .ReturnsAsync(Result<int>.Success(2));
        commandBus.Setup(x => x.SendAsync<BatchDisableUsersCommand, int>(
                It.IsAny<BatchDisableUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback<BatchDisableUsersCommand, CancellationToken>((command, _) => disableCommand = command)
            .ReturnsAsync(Result<int>.Success(2));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-batch" }
            }
        };

        var enableResult = await controller.BatchEnableAsync(new BatchUserIdsRequest
        {
            UserIds = new[] { "u-a", "u-b" }
        }, CancellationToken.None);
        var disableResult = await controller.BatchDisableAsync(new BatchUserIdsRequest
        {
            UserIds = new[] { "u-a", "u-b" }
        }, CancellationToken.None);

        enableResult.Should().BeOfType<OkObjectResult>();
        disableResult.Should().BeOfType<OkObjectResult>();
        enableCommand.Should().NotBeNull();
        disableCommand.Should().NotBeNull();
        enableCommand!.UserIds.Should().BeEquivalentTo("u-a", "u-b");
        disableCommand!.UserIds.Should().BeEquivalentTo("u-a", "u-b");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_BatchEnableFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<BatchEnableUsersCommand, int>(
                It.IsAny<BatchEnableUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<int>.Fail("batch failed", "VALIDATION_FAILED"));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-batch-fail" }
            }
        };

        var result = await controller.BatchEnableAsync(new BatchUserIdsRequest
        {
            UserIds = new[] { "u-a" }
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("VALIDATION_FAILED");
    }

    [Test]
    public async Task Should_ReturnExcelFile_When_UsersExportedWithXlsxAlias()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-302", "导出用户2", "u302@test.local", "Active", new[] { "user" }, DateTime.UtcNow)
            });
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export-xlsx",
                    Request = { QueryString = new QueryString("?format=xlsx") }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("application/vnd.ms-excel");
        file.FileDownloadName.Should().Be("users.xls");
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_ImportUsersFailed()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(
                It.IsAny<ImportUsersCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyCollection<UserSummary>>.Fail("import failed", "USER_IMPORT_DUPLICATE_ID"));
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-user-import-fail" }
            }
        };

        var result = await controller.ImportAsync(new ImportUsersRequest
        {
            Users = new[]
            {
                new ImportUserItemRequest
                {
                    UserId = "u-dup",
                    DisplayName = "重复用户",
                    Email = "dup@test.local",
                    Roles = new[] { "user" }
                }
            }
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_IMPORT_DUPLICATE_ID");
    }

    [Test]
    public async Task Should_EscapeQuotesAndNewLines_When_ExportCsv()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-400", "导出\"用户\nA", "u400@test.local", "Active", new[] { "user" }, DateTime.UtcNow)
            });
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export-escape",
                    Request = { QueryString = QueryString.Empty }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        string csv = Encoding.UTF8.GetString(file.FileContents);
        csv.Should().Contain("\"导出\"\"用户\nA\"");
    }

    [Test]
    public async Task Should_PrefixDangerousFormulaValues_When_ExportCsv()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("=cmd", "+恶意用户", "@test.local", "-Active", new[] { "=admin" }, DateTime.UtcNow)
            });
        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export-formula-csv",
                    Request = { QueryString = QueryString.Empty }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        string csv = Encoding.UTF8.GetString(file.FileContents);
        csv.Should().Contain("'=cmd");
        csv.Should().Contain("'+恶意用户");
        csv.Should().Contain("'@test.local");
        csv.Should().Contain("'-Active");
        csv.Should().Contain("'=admin");
    }

    [Test]
    public async Task Should_PrefixDangerousFormulaValues_When_ExportExcel()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
                It.IsAny<GetUserListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserSummary("u-500", "=导出用户", "safe@test.local", "Active", new[] { "@ops" }, DateTime.UtcNow)
            });

        var controller = new UserController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    TraceIdentifier = "trace-user-export-formula-excel",
                    Request = { QueryString = new QueryString("?format=excel") }
                }
            }
        };

        var result = await controller.ExportAsync(false, null, null, CancellationToken.None);

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        string xml = Encoding.UTF8.GetString(file.FileContents);
        xml.Should().Contain("&apos;=导出用户");
        xml.Should().Contain("&apos;@ops");
    }
}


