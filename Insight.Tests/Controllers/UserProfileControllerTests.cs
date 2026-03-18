using FluentAssertions;
using Insight.Application.Modules.UserProfileManagement.Commands;
using Insight.Application.Modules.UserProfileManagement.Models;
using Insight.Application.Modules.UserProfileManagement.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Modules.UserProfileManagement.Controllers.Api;
using Insight.Web.Modules.UserProfileManagement.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Controllers;

[TestFixture]
public class UserProfileControllerTests
{
    [Test]
    public async Task Should_UpsertFieldDefinition_When_CommandSucceeds()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<UpsertUserProfileFieldDefinitionCommand, UserProfileFieldDefinitionSummary>(
                It.IsAny<UpsertUserProfileFieldDefinitionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileFieldDefinitionSummary>.Success(
                new UserProfileFieldDefinitionSummary("mobile_phone", "手机号", "Text", false, true, false, 11, null, Array.Empty<string>(), "Contact", 1, "desc")));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-definition");

        var result = await controller.UpsertFieldDefinitionAsync(new UpsertUserProfileFieldDefinitionRequest
        {
            FieldCode = "mobile_phone",
            DisplayName = "手机号",
            ValueType = "Text",
            MaxLength = 11,
            GroupName = "Contact",
            SortOrder = 1,
            Description = "desc"
        }, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-profile-definition");
    }

    [Test]
    public async Task Should_UpsertFieldGrant_When_CommandSucceeds()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<UpsertUserProfileFieldGrantCommand, UserProfileFieldGrantSummary>(
                It.IsAny<UpsertUserProfileFieldGrantCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileFieldGrantSummary>.Success(
                new UserProfileFieldGrantSummary("CRM", "mobile_phone", true, true, true)));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-grant");

        var result = await controller.UpsertFieldGrantAsync(new UpsertUserProfileFieldGrantRequest
        {
            ConsumerModuleName = "CRM",
            FieldCode = "mobile_phone",
            CanRead = true,
            CanWrite = true
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_UpsertFieldAlias_When_CommandSucceeds()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<UpsertUserProfileFieldAliasCommand, UserProfileFieldAliasSummary>(
                It.IsAny<UpsertUserProfileFieldAliasCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileFieldAliasSummary>.Success(
                new UserProfileFieldAliasSummary("CRM", "customer_mobile", "mobile_phone", true)));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-alias");

        var result = await controller.UpsertFieldAliasAsync(new UpsertUserProfileFieldAliasRequest
        {
            ConsumerModuleName = "CRM",
            AliasCode = "customer_mobile",
            FieldCode = "mobile_phone"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_UpsertReference_When_CommandSucceeds()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<UpsertUserProfileValueReferenceCommand, UserProfileValueReferenceSummary>(
                It.IsAny<UpsertUserProfileValueReferenceCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileValueReferenceSummary>.Success(
                new UserProfileValueReferenceSummary("CRM", "u-1", "mobile_phone", "Customer", "C-001")));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-reference");

        var result = await controller.UpsertReferenceAsync(new UpsertUserProfileValueReferenceRequest
        {
            ConsumerModuleName = "CRM",
            UserId = "u-1",
            FieldCode = "mobile_phone",
            BusinessType = "Customer",
            BusinessId = "C-001"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_SetValue_When_CommandSucceeds()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<SetUserProfileValueCommand, UserProfileValueItem>(
                It.IsAny<SetUserProfileValueCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileValueItem>.Success(
                new UserProfileValueItem("mobile_phone", "mobile_phone", "手机号", "13800138000", false, false, true, "FieldCode")));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-set");

        var result = await controller.SetValueAsync("u-1", "mobile_phone", new SetUserProfileValueRequest
        {
            ConsumerModuleName = "CRM",
            Value = "13800138000"
        }, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Should_ReturnBadRequest_When_DeleteValueFailed()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        commandBus.Setup(item => item.SendAsync<DeleteUserProfileValueCommand, UserProfileValueItem>(
                It.IsAny<DeleteUserProfileValueCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<UserProfileValueItem>.Fail("delete failed", "USER_PROFILE_NOT_FOUND"));
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-delete");

        var result = await controller.DeleteValueAsync("u-1", "mobile_phone", new DeleteUserProfileValueRequest
        {
            ConsumerModuleName = "CRM"
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(400);
        var response = objectResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_PROFILE_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_UserProfileMissing()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        queryBus.Setup(item => item.SendAsync<GetUserProfileQuery, UserProfileDetail>(
                It.IsAny<GetUserProfileQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserProfileDetail?)null);
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-get");

        var result = await controller.GetAsync("u-404", "CRM", "mobile_phone,customer_mobile", CancellationToken.None);

        var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        var response = notFound.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeFalse();
        response.Code.Should().Be("USER_PROFILE_NOT_FOUND");
        response.TraceId.Should().Be("trace-profile-get");
    }

    [Test]
    public async Task Should_ReturnCatalog_When_ItemsExist()
    {
        Mock<ICommandBus> commandBus = new();
        Mock<IQueryBus> queryBus = new();
        queryBus.Setup(item => item.SendAsync<GetUserProfileFieldCatalogQuery, IReadOnlyList<UserProfileFieldCatalogItem>>(
                It.IsAny<GetUserProfileFieldCatalogQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new UserProfileFieldCatalogItem(
                    "customer_mobile",
                    "mobile_phone",
                    "手机号",
                    "Text",
                    false,
                    false,
                    11,
                    null,
                    Array.Empty<string>(),
                    "Contact",
                    1,
                    true,
                    true,
                    "Alias",
                    "desc")
            ]);
        var controller = CreateController(commandBus.Object, queryBus.Object, "trace-profile-catalog");

        var result = await controller.GetCatalogAsync("CRM", true, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-profile-catalog");
    }

    private static UserProfileController CreateController(ICommandBus commandBus, IQueryBus queryBus, string traceId)
    {
        return new UserProfileController(commandBus, queryBus)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = traceId }
            }
        };
    }
}
