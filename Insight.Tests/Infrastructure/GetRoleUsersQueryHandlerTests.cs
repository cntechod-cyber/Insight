using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Tests.Web;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetRoleUsersQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnFailure_When_RoleNameMissing()
    {
        await using var context = CreateContext("role-users-missing");
        var handler = new GetRoleUsersQueryHandler(context);

        var result = await handler.HandleAsync(new GetRoleUsersQuery { RoleName = " " }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_NAME_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnPagedUsers_When_RoleMatched()
    {
        await using var context = CreateContext("role-users-paged");
        context.UserAccounts.AddRange(
            new UserAccount
            {
                UserId = "u-1",
                DisplayName = "User One",
                Email = "u1@test.local",
                Roles = "admin,operator",
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new UserAccount
            {
                UserId = "u-2",
                DisplayName = "User Two",
                Email = "u2@test.local",
                Roles = "admin",
                Status = UserStatus.Disabled,
                CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                CreatedBy = "seed"
            },
            new UserAccount
            {
                UserId = "u-3",
                DisplayName = "User Three",
                Email = "u3@test.local",
                Roles = "user",
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var handler = new GetRoleUsersQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetRoleUsersQuery { RoleName = "admin", Page = 1, PageSize = 1 },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.TotalCount.Should().Be(2);
        result.Value.Items.Should().HaveCount(1);
        result.Value.Items[0].Roles.Should().Contain("admin");
    }

    [Test]
    public async Task Should_RestrictRoleUsersByDepartmentScope()
    {
        await using var context = CreateContext("role-users-scope");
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
                UserId = "u-30",
                DisplayName = "User Thirty",
                Email = "u30@test.local",
                Roles = "dept-admin,admin",
                DepartmentId = 30,
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            },
            new UserAccount
            {
                UserId = "u-31",
                DisplayName = "User Thirty One",
                Email = "u31@test.local",
                Roles = "admin",
                DepartmentId = 31,
                Status = UserStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "seed"
            });
        await context.SaveChangesAsync();
        var accessor = new CoreFlowRequestContextAccessor("u-30", new[] { "dept-admin" }, "trace-3", true);
        var handler = new GetRoleUsersQueryHandler(context, accessor);

        var result = await handler.HandleAsync(
            new GetRoleUsersQuery { RoleName = "admin", Page = 1, PageSize = 10 },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.TotalCount.Should().Be(1);
        result.Value.Items.Should().ContainSingle(item => item.UserId == "u-30");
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


