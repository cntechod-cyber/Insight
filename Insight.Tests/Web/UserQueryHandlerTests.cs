using FluentAssertions;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class UserQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnUserSummary_When_UserExists()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-user-by-id")
            .Options;
        await using var context = new AppDbContext(options);
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-lookup",
            DisplayName = "查询用户",
            Email = "lookup@test.local",
            Roles = "admin,operator",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserByUserIdQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserByUserIdQuery { UserId = "u-lookup" }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Roles.Should().BeEquivalentTo("admin", "operator");
    }

    [Test]
    public async Task Should_FilterActiveUsers_When_ActiveOnlyIsTrue()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("get-user-list")
            .Options;
        await using var context = new AppDbContext(options);
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-active",
            DisplayName = "启用用户",
            Email = "active@test.local",
            Roles = "user",
            Status = UserStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "u-disabled",
            DisplayName = "禁用用户",
            Email = "disabled@test.local",
            Roles = "user",
            Status = UserStatus.Disabled,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var handler = new GetUserListQueryHandler(context);

        var result = await handler.HandleAsync(new GetUserListQuery { ActiveOnly = true }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().HaveCount(1);
        result.Value![0].UserId.Should().Be("u-active");
    }
}


