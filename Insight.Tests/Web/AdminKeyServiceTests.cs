using FluentAssertions;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using System.Security.Cryptography;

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

    [Test]
    public async Task Should_ReturnFalse_When_AdminKeyExpired()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-expired", DateTime.UtcNow.AddMinutes(-10), false);
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync("admin-expired", CancellationToken.None);

        valid.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnFalse_When_AdminKeyRevoked()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await SeedAdminKeyAsync(context, "admin-revoked", DateTime.UtcNow.AddHours(1), true);
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync("admin-revoked", CancellationToken.None);

        valid.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnFalse_When_AdminKeyMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync(" ", CancellationToken.None);

        valid.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnFalse_When_AdminKeyHashInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.AdminKeys.AddAsync(new AdminKey
        {
            KeyHash = "not-base64",
            Salt = "not-base64",
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
        var service = new AdminKeyService(context);

        bool valid = await service.ValidateAsync("admin-invalid", CancellationToken.None);

        valid.Should().BeFalse();
    }

    private static async Task SeedAdminKeyAsync(AppDbContext context, string plainText)
    {
        await SeedAdminKeyAsync(context, plainText, DateTime.UtcNow.AddHours(1), false);
    }

    private static async Task SeedAdminKeyAsync(AppDbContext context, string plainText, DateTime expiresAt, bool isRevoked)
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
            ExpiresAt = expiresAt,
            IsRevoked = isRevoked,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "test"
        });
        await context.SaveChangesAsync();
    }
}


