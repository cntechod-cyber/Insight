using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.PermissionManagement.Enums;
using Insight.Application.Modules.PermissionManagement.Models;
using Insight.Application.Modules.PermissionManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.PermissionManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetPermissionTreeQueryHandlerTests
{
    [Test]
    public async Task Should_BuildTreeFromPermissionResources_When_ResourcesExist()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using AppDbContext context = new(options);
        context.PermissionResources.AddRange(
            new PermissionResource
            {
                Id = 1,
                ResourceKey = "menu:users",
                Name = "Users",
                DisplayName = "用户管理",
                Module = "Users",
                ResourceType = (int)PermissionResourceType.Menu
            },
            new PermissionResource
            {
                Id = 2,
                ParentId = 1,
                ResourceKey = "api:users.read",
                Name = "Read",
                DisplayName = "查看用户",
                Module = "Users",
                ResourceType = (int)PermissionResourceType.Api
            });
        await context.SaveChangesAsync();
        Mock<IModulePermissionRegistry> registry = new();
        var handler = new GetPermissionTreeQueryHandler(context, registry.Object);

        var result = await handler.HandleAsync(new GetPermissionTreeQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().ContainSingle();
        PermissionTreeNode root = result.Value.Single();
        root.Id.Should().Be("menu:users");
        root.Children.Should().ContainSingle();
        root.Children.Single().Id.Should().Be("api:users.read");
        registry.Verify(item => item.GetAll(), Times.Never);
    }

    [Test]
    public async Task Should_FallbackToRegistryPermissions_When_NoResourcesExist()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using AppDbContext context = new(options);
        Mock<IModulePermissionRegistry> registry = new();
        registry.Setup(item => item.GetAll()).Returns(
        [
            new PermissionDefinition("users.write", "写入用户", "Users"),
            new PermissionDefinition("users.read", "读取用户", "Users"),
            new PermissionDefinition("audit.read", "读取审计", "Audit")
        ]);
        var handler = new GetPermissionTreeQueryHandler(context, registry.Object);

        var result = await handler.HandleAsync(new GetPermissionTreeQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Select(item => item.Id).Should().ContainInOrder("module:Audit", "module:Users");
        PermissionTreeNode usersNode = result.Value.Single(item => item.Id == "module:Users");
        usersNode.Children.Select(item => item.Id).Should().ContainInOrder("permission:users.read", "permission:users.write");
    }
}
