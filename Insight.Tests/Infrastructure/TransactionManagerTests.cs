// @file transaction-manager-tests.cs
// @description 事务管理器单元测试。

using FluentAssertions;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services.Transaction;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 事务管理器测试。
/// </summary>
[TestFixture]
public class TransactionManagerTests
{
    /// <summary>
    /// 测试事务提交流程。
    /// </summary>
    [Test]
    public async Task Should_CommitTransaction_When_BeginAndCommitCalled()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);

        await manager.BeginTransactionAsync(CancellationToken.None);
        await manager.SaveChangesAsync(CancellationToken.None);
        await manager.CommitTransactionAsync(CancellationToken.None);
    }

    /// <summary>
    /// 测试事务回滚流程。
    /// </summary>
    [Test]
    public async Task Should_RollbackTransaction_When_RollbackCalled()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);

        await manager.BeginTransactionAsync(CancellationToken.None);
        await manager.RollbackTransactionAsync(CancellationToken.None);
    }

    /// <summary>
    /// 测试没有活动事务时提交会抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_CommitWithoutActiveTransaction()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);

        var action = async () => await manager.CommitTransactionAsync(CancellationToken.None);
        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>
    /// 测试没有活动事务时回滚会抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowException_When_RollbackWithoutActiveTransaction()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);

        var action = async () => await manager.RollbackTransactionAsync(CancellationToken.None);
        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>
    /// 测试执行策略执行器能够执行操作。
    /// </summary>
    [Test]
    public async Task Should_ExecuteOperation_When_UsingExecutor()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);
        var executor = manager.CreateExecutor();
        var result = await executor.ExecuteAsync(() => Task.FromResult(5));

        result.Should().Be(5);
    }

    [Test]
    public async Task Should_ThrowException_When_BeginTransactionTwice()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new TransactionManager(context);

        await manager.BeginTransactionAsync(CancellationToken.None);
        Func<Task> action = () => manager.BeginTransactionAsync(CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}


