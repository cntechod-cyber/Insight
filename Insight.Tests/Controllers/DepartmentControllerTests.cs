using FluentAssertions;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Shared.Results.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class DepartmentControllerTests
{
    [Test]
    public async Task Should_ReturnDepartmentList_When_Querying()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetDepartmentListQuery, IReadOnlyCollection<DepartmentSummary>>(
                It.IsAny<GetDepartmentListQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new DepartmentSummary(1, "D1", "部门一", null, true, DateTime.UtcNow)
            });
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.GetDepartmentsAsync(false, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_CreateDepartment_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        CreateDepartmentCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<CreateDepartmentCommand, DepartmentSummary>(It.IsAny<CreateDepartmentCommand>(), It.IsAny<CancellationToken>()))
            .Callback<CreateDepartmentCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<DepartmentSummary>.Success(new DepartmentSummary(1, "D2", "部门二", null, true, DateTime.UtcNow)));
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.CreateDepartmentAsync(new CreateDepartmentRequest
        {
            DepartmentCode = "D2",
            Name = "部门二",
            ParentId = null
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.DepartmentCode.Should().Be("D2");
        captured.Name.Should().Be("部门二");
    }

    [Test]
    public async Task Should_UpdateDepartment_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        UpdateDepartmentCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<UpdateDepartmentCommand, DepartmentSummary>(It.IsAny<UpdateDepartmentCommand>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateDepartmentCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<DepartmentSummary>.Success(new DepartmentSummary(2, "D3", "部门三", 1, true, DateTime.UtcNow)));
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.UpdateDepartmentAsync(2, new UpdateDepartmentRequest
        {
            DepartmentCode = "D3",
            Name = "部门三",
            ParentId = 1
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Id.Should().Be(2);
        captured.DepartmentCode.Should().Be("D3");
        captured.Name.Should().Be("部门三");
        captured.ParentId.Should().Be(1);
    }

    [Test]
    public async Task Should_EnableDepartment_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        EnableDepartmentCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<EnableDepartmentCommand, bool>(It.IsAny<EnableDepartmentCommand>(), It.IsAny<CancellationToken>()))
            .Callback<EnableDepartmentCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<bool>.Success(true));
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.EnableDepartmentAsync(3, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Id.Should().Be(3);
    }

    [Test]
    public async Task Should_DisableDepartment_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        DisableDepartmentCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<DisableDepartmentCommand, bool>(It.IsAny<DisableDepartmentCommand>(), It.IsAny<CancellationToken>()))
            .Callback<DisableDepartmentCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<bool>.Success(true));
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.DisableDepartmentAsync(4, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Id.Should().Be(4);
    }

    [Test]
    public async Task Should_DeleteDepartment_When_CommandSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        DeleteDepartmentCommand? captured = null;
        commandBus.Setup(x => x.SendAsync<DeleteDepartmentCommand, bool>(It.IsAny<DeleteDepartmentCommand>(), It.IsAny<CancellationToken>()))
            .Callback<DeleteDepartmentCommand, CancellationToken>((command, _) => captured = command)
            .ReturnsAsync(Result<bool>.Success(true));
        var controller = CreateController(commandBus, queryBus);

        var result = await controller.DeleteDepartmentAsync(5, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        captured.Should().NotBeNull();
        captured!.Id.Should().Be(5);
    }

    private static DepartmentController CreateController(Mock<ICommandBus> commandBus, Mock<IQueryBus> queryBus)
    {
        return new DepartmentController(commandBus.Object, queryBus.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-department" }
            }
        };
    }
}


