using FluentAssertions;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserProfileManagement.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 用户扩展资料默认种子初始化器测试。
/// </summary>
[TestFixture]
public class UserProfileSeedInitializerTests
{
    /// <summary>
    /// 测试初始化器写入默认字段、授权与别名。
    /// </summary>
    [Test]
    public async Task Should_SeedUserProfileMetadata_When_SeedExecuted()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var initializer = new UserProfileSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new Mock<ILogger<UserProfileSeedInitializer>>().Object);

        await initializer.SeedAsync(CancellationToken.None);

        context.UserProfileFieldDefinitions.Should().Contain(item => item.FieldCode == "mobile_phone" && item.IsSensitive);
        context.UserProfileFieldDefinitions.Should().Contain(item => item.FieldCode == "customer_level" && item.OptionItemsSerialized == "A\nB\nC");
        context.UserProfileFieldGrants.Should().Contain(item => item.ModuleName == "UserManagement" && item.FieldCode == "wechat_id" && item.CanWrite);
        context.UserProfileFieldAliases.Should().Contain(item => item.ModuleName == "UserManagement" && item.AliasCode == "phone_number" && item.FieldCode == "mobile_phone");
    }

    /// <summary>
    /// 测试重复执行初始化不会产生重复种子。
    /// </summary>
    [Test]
    public async Task Should_NotDuplicateUserProfileMetadata_When_SeedExecutedTwice()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var initializer = new UserProfileSeedInitializer(
            context,
            new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context),
            new Mock<ILogger<UserProfileSeedInitializer>>().Object);

        await initializer.SeedAsync(CancellationToken.None);
        await initializer.SeedAsync(CancellationToken.None);

        int fieldCount = await context.UserProfileFieldDefinitions.CountAsync();
        int distinctFieldCount = await context.UserProfileFieldDefinitions
            .Select(item => item.FieldCode)
            .Distinct()
            .CountAsync();
        fieldCount.Should().Be(distinctFieldCount);

        int grantCount = await context.UserProfileFieldGrants.CountAsync();
        int distinctGrantCount = await context.UserProfileFieldGrants
            .Select(item => new { item.ModuleName, item.FieldCode })
            .Distinct()
            .CountAsync();
        grantCount.Should().Be(distinctGrantCount);

        int aliasCount = await context.UserProfileFieldAliases.CountAsync();
        int distinctAliasCount = await context.UserProfileFieldAliases
            .Select(item => new { item.ModuleName, item.AliasCode })
            .Distinct()
            .CountAsync();
        aliasCount.Should().Be(distinctAliasCount);
    }
}
