using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Security;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RolePermissionCheckerTests
{
    [Test]
    public async Task Should_ReturnFalse_When_InputEmpty()
    {
        await using var context = CreateContext("role-permission-empty");
        var checker = new RolePermissionChecker(context);

        bool result1 = await checker.HasAnyPermissionAsync(Array.Empty<string>(), new[] { "perm.read" }, CancellationToken.None);
        bool result2 = await checker.HasAnyPermissionAsync(new[] { "admin" }, Array.Empty<string>(), CancellationToken.None);

        result1.Should().BeFalse();
        result2.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnTrue_When_PermissionMatched()
    {
        await using var context = CreateContext("role-permission-match");
        context.RolePermissionBindings.Add(new RolePermissionBinding
        {
            RoleName = "admin",
            PermissionName = "perm.read",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var checker = new RolePermissionChecker(context);

        bool result = await checker.HasAnyPermissionAsync(new[] { " admin " }, new[] { "perm.read" }, CancellationToken.None);

        result.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_NormalizedInputsEmpty()
    {
        await using var context = CreateContext("role-permission-normalized-empty");
        var checker = new RolePermissionChecker(context);

        bool result = await checker.HasAnyPermissionAsync(new[] { " " }, new[] { " " }, CancellationToken.None);

        result.Should().BeFalse();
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
