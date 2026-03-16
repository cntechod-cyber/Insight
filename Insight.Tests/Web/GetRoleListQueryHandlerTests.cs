using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class GetRoleListQueryHandlerTests
{
    [Test]
    public async Task Should_FilterActiveRoles_When_ActiveOnly()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.AddRange(
            new RoleDefinition
            {
                RoleName = "active-role",
                Status = RoleStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            },
            new RoleDefinition
            {
                RoleName = "disabled-role",
                Status = RoleStatus.Disabled,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new GetRoleListQueryHandler(context);

        var result = await handler.HandleAsync(new GetRoleListQuery { ActiveOnly = true }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().ContainSingle(item => item.RoleName == "active-role");
        result.Value.Items.Should().NotContain(item => item.RoleName == "disabled-role");
    }

    [Test]
    public async Task Should_ReturnFailure_When_StatusInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new GetRoleListQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetRoleListQuery { Status = "UnknownStatus" },
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ROLE_STATUS_INVALID");
    }

    [Test]
    public async Task Should_ApplyPagingAndFilters_When_QueryProvided()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.RoleDefinitions.AddRange(
            new RoleDefinition
            {
                RoleName = "admin-core",
                Description = "核心管理员",
                Status = RoleStatus.Active,
                DataScope = RoleDataScope.Department,
                CreatedAt = new DateTime(2026, 3, 9, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy = "test"
            },
            new RoleDefinition
            {
                RoleName = "admin-audit",
                Description = "审计管理员",
                Status = RoleStatus.Active,
                DataScope = RoleDataScope.All,
                CreatedAt = new DateTime(2026, 3, 8, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy = "test"
            },
            new RoleDefinition
            {
                RoleName = "guest",
                Description = "访客",
                Status = RoleStatus.Disabled,
                CreatedAt = new DateTime(2026, 3, 7, 0, 0, 0, DateTimeKind.Utc),
                CreatedBy = "test"
            });
        await context.SaveChangesAsync();
        var handler = new GetRoleListQueryHandler(context);

        var result = await handler.HandleAsync(
            new GetRoleListQuery
            {
                Name = "admin",
                Status = "Active",
                DataScope = "Department",
                CreatedFrom = new DateTime(2026, 3, 8, 0, 0, 0, DateTimeKind.Utc),
                Keyword = "管理员",
                Page = 1,
                PageSize = 1
            },
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.TotalCount.Should().Be(1);
        result.Value.PageSize.Should().Be(1);
        result.Value.Items.Should().HaveCount(1);
        result.Value.Items[0].RoleName.Should().Be("admin-core");
        result.Value.Items[0].DataScope.Should().Be("Department");
    }
}


