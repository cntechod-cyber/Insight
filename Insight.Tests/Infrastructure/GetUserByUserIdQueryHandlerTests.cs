using FluentAssertions;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Tests.Web;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetUserByUserIdQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_UserIdMissing()
    {
        await using var context = CreateContext("user-by-id-missing");
        var handler = new GetUserByUserIdQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = " " }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_ID_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnNull_When_UserNotFound()
    {
        await using var context = CreateContext("user-by-id-notfound");
        var handler = new GetUserByUserIdQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = "u-404" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Test]
    public async Task Should_ReturnSummary_When_UserExists()
    {
        await using var context = CreateContext("user-by-id-exists");
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-1",
            DisplayName = "User One",
            Email = "u1@test.local",
            Roles = "admin, admin , user, ",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetUserByUserIdQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = "u-1" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().BeEquivalentTo(new[] { "admin", "user" });
        result.Value.Status.Should().Be(UserStatus.Active.ToString());
    }

    [Test]
    public async Task Should_ReturnEmptyRoles_When_RolesMissing()
    {
        await using var context = CreateContext("user-by-id-empty-roles");
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-2",
            DisplayName = "User Two",
            Email = "u2@test.local",
            Roles = " ",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetUserByUserIdQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = "u-2" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Roles.Should().BeEmpty();
    }

    [Test]
    public async Task Should_ReturnNull_When_UserOutOfScope()
    {
        await using var context = CreateContext("user-by-id-scope");
        context.RoleDefinitions.Add(new RoleDefinition
        {
            RoleName = "dept-user",
            Status = RoleStatus.Active,
            DataScope = RoleDataScope.Department,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-20",
                DisplayName = "User Twenty",
                Email = "u20@test.local",
                Roles = "dept-user",
                DepartmentId = 20,
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            },
            new UserAccount
            {
                UserId = "u-21",
                DisplayName = "User Twenty One",
                Email = "u21@test.local",
                Roles = "user",
                DepartmentId = 21,
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-20", new[] { "dept-user" }, "trace-2", true);
        var handler = new GetUserByUserIdQueryHandler(context, accessor);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = "u-21" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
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


