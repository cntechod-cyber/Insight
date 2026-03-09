using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Queries;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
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
        result.Value.Should().ContainSingle(item => item.RoleName == "active-role");
        result.Value.Should().NotContain(item => item.RoleName == "disabled-role");
    }
}
