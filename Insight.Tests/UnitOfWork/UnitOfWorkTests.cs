using FluentAssertions;
using Insight.Infrastructure.Repositories;
using Insight.Infrastructure.UnitOfWork;
using Insight.Tests.Repositories;
using Insight.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using static Insight.Tests.Repositories.TestDbContext;

namespace Insight.Tests.UnitOfWork;

/// <summary>
/// 工作单元测试。
/// </summary>
[TestFixture]
public class UnitOfWorkTests : TestBase
{
    /// <summary>
    /// 测试数据库上下文。
    /// </summary>
    private TestDbContext _dbContext = null!;

    /// <summary>
    /// 工作单元实例。
    /// </summary>
    private global::Insight.Infrastructure.UnitOfWork.UnitOfWork _unitOfWork = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new TestDbContext(options);
        _unitOfWork = new global::Insight.Infrastructure.UnitOfWork.UnitOfWork(_dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext?.Dispose();
    }

    /// <summary>
    /// 测试提交变更。
    /// </summary>
    [Test]
    public async Task Should_CommitChanges_When_EntitiesAdded()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);

        // Act
        await _unitOfWork.CommitAsync();

        // Assert
        var saved = await _dbContext.TestEntities.FirstOrDefaultAsync(e => e.Name == "Test Entity");
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("Test Entity");
    }

    /// <summary>
    /// 测试回滚未提交的变更。
    /// </summary>
    [Test]
    public async Task Should_RollbackChanges_When_RollbackCalled()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);

        // Act
        await _unitOfWork.RollbackAsync();

        // Assert
        var count = _dbContext.TestEntities.Local.Count;
        count.Should().Be(0);
    }

    /// <summary>
    /// 测试回滚修改的实体。
    /// </summary>
    [Test]
    public async Task Should_RollbackModifiedEntity_When_RollbackCalled()
    {
        // Arrange
        var entity = new TestEntity { Name = "Original Name" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        var originalName = entity.Name;
        entity.Name = "Modified Name";

        // Act
        await _unitOfWork.RollbackAsync();

        // Assert
        entity.Name.Should().Be(originalName);
    }

    /// <summary>
    /// 测试提交多个实体。
    /// </summary>
    [Test]
    public async Task Should_CommitMultipleEntities()
    {
        // Arrange
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 1" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 2" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 3" });

        // Act
        await _unitOfWork.CommitAsync();

        // Assert
        var count = await _dbContext.TestEntities.CountAsync();
        count.Should().Be(3);
    }

    /// <summary>
    /// 测试提交暂存变更。
    /// </summary>
    [Test]
    public async Task Should_CommitStagedChanges()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        entity.Name = "Modified Name";

        // Act
        await _unitOfWork.CommitAsync();

        // Assert
        var updated = await _dbContext.TestEntities.FirstOrDefaultAsync(e => e.Id == entity.Id);
        updated!.Name.Should().Be("Modified Name");
    }

    /// <summary>
    /// 测试提交删除的实体。
    /// </summary>
    [Test]
    public async Task Should_CommitDeletedEntity()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        _dbContext.TestEntities.Remove(entity);

        // Act
        await _unitOfWork.CommitAsync();

        // Assert
        var count = await _dbContext.TestEntities.CountAsync();
        count.Should().Be(0);
    }

    /// <summary>
    /// 测试使用存储库进行提交。
    /// </summary>
    [Test]
    public async Task Should_GetRepository_And_CommitChanges()
    {
        // Arrange
        var repository = _unitOfWork.GetRepository<TestEntity, int>();
        var entity = new TestEntity { Name = "Test Entity" };

        // Act
        await repository.AddAsync(entity);
        await _unitOfWork.CommitAsync();

        // Assert
        var saved = await _dbContext.TestEntities.FirstOrDefaultAsync(e => e.Name == "Test Entity");
        saved.Should().NotBeNull();
    }

    /// <summary>
    /// 测试同一存储库实例缓存。
    /// </summary>
    [Test]
    public void Should_ReturnSameRepository_When_RequestedMultipleTimes()
    {
        // Act
        var repo1 = _unitOfWork.GetRepository<TestEntity, int>();
        var repo2 = _unitOfWork.GetRepository<TestEntity, int>();

        // Assert
        repo1.Should().BeSameAs(repo2);
    }

    /// <summary>
    /// 测试提交带取消令牌。
    /// </summary>
    [Test]
    public async Task Should_CommitWithCancellationToken()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        var cancellationToken = new CancellationToken();

        // Act
        await _unitOfWork.CommitAsync(cancellationToken);

        // Assert
        var saved = await _dbContext.TestEntities.FirstOrDefaultAsync(e => e.Name == "Test Entity");
        saved.Should().NotBeNull();
    }

    /// <summary>
    /// 测试回滚带取消令牌。
    /// </summary>
    [Test]
    public async Task Should_RollbackWithCancellationToken()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        var cancellationToken = new CancellationToken();

        // Act
        await _unitOfWork.RollbackAsync(cancellationToken);

        // Assert
        var count = _dbContext.TestEntities.Local.Count;
        count.Should().Be(0);
    }
}
