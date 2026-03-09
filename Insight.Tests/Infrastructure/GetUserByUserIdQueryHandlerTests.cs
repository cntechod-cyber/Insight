using FluentAssertions;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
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
