using FluentAssertions;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Tests.Web;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetUserListQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnAllUsers_When_NotFiltered()
    {
        await using var context = CreateContext("user-list-all");
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-1",
                DisplayName = "User One",
                Email = "u1@test.local",
                Roles = "",
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            },
            new UserAccount
            {
                UserId = "u-2",
                DisplayName = "User Two",
                Email = "u2@test.local",
                Roles = "user",
                Status = UserStatus.Disabled,
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        var handler = new GetUserListQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserListQuery { ActiveOnly = false }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
    }

    [Test]
    public async Task Should_ReturnActiveUsers_When_Filtered()
    {
        await using var context = CreateContext("user-list-active");
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-1",
                DisplayName = "User One",
                Email = "u1@test.local",
                Roles = "admin",
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            },
            new UserAccount
            {
                UserId = "u-2",
                DisplayName = "User Two",
                Email = "u2@test.local",
                Roles = "user",
                Status = UserStatus.Disabled,
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        var handler = new GetUserListQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserListQuery { ActiveOnly = true }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle(user => user.UserId == "u-1");
        result.Value!.First().Roles.Should().BeEquivalentTo(new[] { "admin" });
    }

    [Test]
    public async Task Should_RestrictUsersByDepartmentScope()
    {
        await using var context = CreateContext("user-list-scope");
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "dept-admin",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Department,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-10",
                DisplayName = "User Ten",
                Email = "u10@test.local",
                Roles = "dept-admin",
                Status = UserStatus.Active,
                DepartmentId = 10,
                CreatedAt = DateTime.UtcNow
            },
            new UserAccount
            {
                UserId = "u-11",
                DisplayName = "User Eleven",
                Email = "u11@test.local",
                Roles = "user",
                Status = UserStatus.Active,
                DepartmentId = 11,
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-10", new[] { "dept-admin" }, "trace-1", true);
        var handler = new GetUserListQueryHandler(context, accessor);

        var result = await handler.HandleAsync(new GetUserListQuery { ActiveOnly = false }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value!.Single().UserId.Should().Be("u-10");
    }

    private static AppDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
