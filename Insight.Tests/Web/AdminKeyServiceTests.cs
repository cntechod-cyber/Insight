using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using System.Security.Cryptography;
using Insight.Infrastructure.Services.Security;

namespace Insight.Tests.Web;

[TestFixture]
public class AdminKeyServiceTests
{
    [Test]
    public async Task Should_ReturnTrue_When_AdminKeyMatchesActiveRecord()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-test-key");
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync("admin-test-key", CancellationToken.None);

        valid.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_AdminKeyDoesNotMatch()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-test-key");
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync("wrong-key", CancellationToken.None);

        valid.Should().BeFalse();
    }

    private static async Task SeedAdminKeyAsync(AppDbContext context, string plainText)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            plainText,
            saltBytes,
            310000,
            HashAlgorithmName.SHA256,
            32);

        await context.AdminKeys.AddAsync(new AdminKey
        {
            KeyHash = Convert.ToBase64String(hashBytes),
            Salt = Convert.ToBase64String(saltBytes),
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
    }
}
