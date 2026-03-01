// @file transaction-behavior-tests.cs
// @description 事务行为单元测试。

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Insight.Application.Behaviors;
using Insight.Application.Interfaces;
using Insight.Shared.UnitOfWork;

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
        var logger = new Mock<ILogger<TransactionBehavior<TestRequest, string>>>();
        var manager = new Mock<ITransactionManager>();
        var executor = new TestAsyncExecutor();

        manager.Setup(m => m.CreateExecutor()).Returns(executor);
        manager.Setup(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var behavior = new TransactionBehavior<TestRequest, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        var result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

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
        var logger = new Mock<ILogger<TransactionBehavior<TestRequest, string>>>();
        var manager = new Mock<ITransactionManager>();
        var executor = new TestAsyncExecutor();

        manager.Setup(m => m.CreateExecutor()).Returns(executor);
        manager.Setup(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        manager.Setup(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var behavior = new TransactionBehavior<TestRequest, string>(logger.Object, manager.Object);
        RequestHandlerDelegate<string> next = () => throw new InvalidOperationException("boom");

        var action = async () => await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        manager.Verify(m => m.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        manager.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        manager.Verify(m => m.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
