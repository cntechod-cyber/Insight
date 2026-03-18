using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Modules.PermissionManagement.Handlers;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetPermissionCatalogQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnPermissionsSortedByModuleAndName_When_RegistryContainsEntries()
    {
        Mock<IModulePermissionRegistry> registry = new();
        registry.Setup(item => item.GetAll()).Returns(
        [
            new PermissionDefinition("users.write", "Write users", "Users"),
            new PermissionDefinition("audit.read", "Read audit", "Audit"),
            new PermissionDefinition("users.read", "Read users", "Users")
        ]);
        var handler = new GetPermissionCatalogQueryHandler(registry.Object);

        var result = await handler.HandleAsync(new GetPermissionCatalogQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Select(item => item.Name).Should().ContainInOrder("audit.read", "users.read", "users.write");
    }
}
