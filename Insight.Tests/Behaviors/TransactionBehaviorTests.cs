// @file transaction-behavior-tests.cs
// @description 事务行为单元测试。

using FluentAssertions;
using Insight.Application.Core.Behaviors;
using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services.Transaction;
using Insight.Models.Entities;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 事务行为测试。
/// </summary>
[TestFixture]
public class TransactionBehaviorTests
{
    /// <summary>
    /// 测试事务行为成功路径提交事务。
    /// </summary>
    [Test]
    public async Task Should_CommitTransaction_When_HandlerSucceeds()
    {
        var logger = new Mock<ILogger<TransactionBehavior<RecoverSystemCommand, string>>>();
        var manager = new Mock<ITransactionManager>();
        var executor = new TestAsyncExecutor();

        manager.Setup(m => m.CreateExecutor()).Returns(executor);
        manager.Setup(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var behavior = new TransactionBehavior<RecoverSystemCommand, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var result = await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);

        result.Should().Be("ok");
        manager.Verify(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        manager.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        manager.Verify(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        manager.Verify(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// 测试事务行为失败路径回滚事务。
    /// </summary>
    [Test]
    public async Task Should_RollbackTransaction_When_HandlerThrows()
    {
        var logger = new Mock<ILogger<TransactionBehavior<RecoverSystemCommand, string>>>();
        var manager = new Mock<ITransactionManager>();
        var executor = new TestAsyncExecutor();

        manager.Setup(m => m.CreateExecutor()).Returns(executor);
        manager.Setup(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var behavior = new TransactionBehavior<RecoverSystemCommand, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => throw new InvalidOperationException("boom");

        var action = async () => await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        manager.Verify(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        manager.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试真实数据库上下文中，处理失败会回滚写入。
    /// </summary>
    [Test]
    public async Task Should_NotPersistEntity_When_HandlerThrowsWithRealDbContext()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var logger = new Mock<ILogger<TransactionBehavior<RecoverSystemCommand, string>>>();
        var manager = new TransactionManager(dbContext);
        var behavior = new TransactionBehavior<RecoverSystemCommand, string>(logger.Object, manager);

        RequestHandlerDelegate<string> next = async () =>
        {
            await dbContext.AdminKeys.AddAsync(new AdminKey
            {
                KeyHash = "hash",
                Salt = "salt",
                ExpiresAt = DateTime.UtcNow.AddDays(30),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test"
            });
            throw new InvalidOperationException("force rollback");
        };

        var action = async () => await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);
        await action.Should().ThrowAsync<InvalidOperationException>();

        int adminKeyCount = await dbContext.AdminKeys.CountAsync();
        adminKeyCount.Should().Be(0);
    }

    [Test]
    public async Task Should_SkipTransaction_When_RequestIsNotCommand()
    {
        var logger = new Mock<ILogger<TransactionBehavior<TestRequest, string>>>();
        var manager = new Mock<ITransactionManager>();
        var behavior = new TransactionBehavior<TestRequest, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        string result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        result.Should().Be("ok");
        manager.Verify(m => m.CreateExecutor(), Times.Never);
        manager.Verify(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Should_RethrowOriginalException_When_RollbackThrows()
    {
        var logger = new Mock<ILogger<TransactionBehavior<RecoverSystemCommand, string>>>();
        var manager = new Mock<ITransactionManager>();
        var executor = new TestAsyncExecutor();

        manager.Setup(m => m.CreateExecutor()).Returns(executor);
        manager.Setup(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("rollback failed"));

        var behavior = new TransactionBehavior<RecoverSystemCommand, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => throw new ApplicationException("boom");

        var action = async () => await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);

        await action.Should().ThrowAsync<ApplicationException>().WithMessage("boom");
        manager.Verify(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

