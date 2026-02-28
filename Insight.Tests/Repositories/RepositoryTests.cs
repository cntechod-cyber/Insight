using FluentAssertions;
using Insight.Infrastructure.Repositories;
using Insight.Shared.Pagination.Models;
using Insight.Tests.Repositories;
using Insight.Tests.Shared;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using static Insight.Tests.Repositories.TestDbContext;

namespace Insight.Tests.Repositories;

/// <summary>
/// 仓储泛型测试。
/// </summary>
[TestFixture]
public class RepositoryTests : TestBase
{
    /// <summary>
    /// 测试数据库上下文。
    /// </summary>
    private TestDbContext _dbContext = null!;

    /// <summary>
    /// 仓储实例。
    /// </summary>
    private Repository<TestEntity, int> _repository = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new TestDbContext(options);
        _repository = new Repository<TestEntity, int>(_dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext?.Dispose();
    }

    /// <summary>
    /// 测试添加实体。
    /// </summary>
    [Test]
    public async Task Should_AddEntity_When_EntityProvided()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity", Description = "Test Description" };

        // Act
        var result = await _repository.AddAsync(entity);
        await _dbContext.SaveChangesAsync();

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Test Entity");
        result.Description.Should().Be("Test Description");
    }

    /// <summary>
    /// 测试根据 ID 获取实体。
    /// </summary>
    [Test]
    public async Task Should_GetEntityById_When_EntityExists()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity", Description = "Test Description" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(entity.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Test Entity");
        result.Id.Should().Be(entity.Id);
    }

    /// <summary>
    /// 测试根据不存在的 ID 获取实体。
    /// </summary>
    [Test]
    public async Task Should_ReturnNull_When_EntityNotFound()
    {
        // Act
        var result = await _repository.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// 测试获取所有实体。
    /// </summary>
    [Test]
    public async Task Should_GetAllEntities()
    {
        // Arrange
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 1" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 2" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 3" });
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().AllSatisfy(e => e.Should().BeOfType<TestEntity>());
    }

    /// <summary>
    /// 测试获取为空的列表。
    /// </summary>
    [Test]
    public async Task Should_ReturnEmptyList_When_NoEntities()
    {
        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        result.Should().BeEmpty();
    }

    /// <summary>
    /// 测试更新实体。
    /// </summary>
    [Test]
    public async Task Should_UpdateEntity_When_EntityProvided()
    {
        // Arrange
        var entity = new TestEntity { Name = "Original Name" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        entity.Name = "Updated Name";

        // Act
        var result = await _repository.UpdateAsync(entity);
        await _dbContext.SaveChangesAsync();

        // Assert
        result.Name.Should().Be("Updated Name");
        var updated = await _dbContext.TestEntities.FirstOrDefaultAsync(e => e.Id == entity.Id);
        updated!.Name.Should().Be("Updated Name");
    }

    /// <summary>
    /// 测试删除实体。
    /// </summary>
    [Test]
    public async Task Should_DeleteEntity_When_EntityProvided()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        // Act
        await _repository.DeleteAsync(entity);
        await _dbContext.SaveChangesAsync();

        // Assert
        var count = await _dbContext.TestEntities.CountAsync();
        count.Should().Be(0);
    }

    /// <summary>
    /// 测试根据 ID 删除实体。
    /// </summary>
    [Test]
    public async Task Should_DeleteEntityById_When_EntityExists()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        // Act
        await _repository.DeleteByIdAsync(entity.Id);
        await _dbContext.SaveChangesAsync();

        // Assert
        var count = await _dbContext.TestEntities.CountAsync();
        count.Should().Be(0);
    }

    /// <summary>
    /// 测试检查实体是否存在。
    /// </summary>
    [Test]
    public async Task Should_ReturnTrue_When_EntityExists()
    {
        // Arrange
        var entity = new TestEntity { Name = "Test Entity" };
        _dbContext.TestEntities.Add(entity);
        await _dbContext.SaveChangesAsync();

        // Act
        var exists = await _repository.ExistsAsync(entity.Id);

        // Assert
        exists.Should().BeTrue();
    }

    /// <summary>
    /// 测试检查不存在的实体。
    /// </summary>
    [Test]
    public async Task Should_ReturnFalse_When_EntityNotExists()
    {
        // Act
        var exists = await _repository.ExistsAsync(999);

        // Assert
        exists.Should().BeFalse();
    }

    /// <summary>
    /// 测试获取实体数量。
    /// </summary>
    [Test]
    public async Task Should_ReturnCorrectCount_When_EntitiesExist()
    {
        // Arrange
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 1" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 2" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 3" });
        await _dbContext.SaveChangesAsync();

        // Act
        var count = await _repository.CountAsync();

        // Assert
        count.Should().Be(3);
    }

    /// <summary>
    /// 测试分页查询。
    /// </summary>
    [Test]
    public async Task Should_GetPagedEntities_When_CalledWithValidRequest()
    {
        // Arrange
        for (int i = 1; i <= 10; i++)
        {
            _dbContext.TestEntities.Add(new TestEntity { Name = $"Entity {i}" });
        }
        await _dbContext.SaveChangesAsync();

        var request = new PaginatedRequest { PageIndex = 0, PageSize = 5 };

        // Act
        var result = await _repository.GetPagedAsync(request);

        // Assert
        result.Items.Should().HaveCount(5);
        result.TotalCount.Should().Be(10);
        result.PageIndex.Should().Be(0);
    }

    /// <summary>
    /// 测试分页的第二页。
    /// </summary>
    [Test]
    public async Task Should_GetSecondPage_When_PaginationRequested()
    {
        // Arrange
        for (int i = 1; i <= 10; i++)
        {
            _dbContext.TestEntities.Add(new TestEntity { Name = $"Entity {i}" });
        }
        await _dbContext.SaveChangesAsync();

        var request = new PaginatedRequest { PageIndex = 1, PageSize = 5 };

        // Act
        var result = await _repository.GetPagedAsync(request);

        // Assert
        result.Items.Should().HaveCount(5);
        result.PageIndex.Should().Be(1);
    }

    /// <summary>
    /// 测试异步枚举实体。
    /// </summary>
    [Test]
    public async Task Should_GetAllEntitiesAsAsyncEnumerable()
    {
        // Arrange
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 1" });
        _dbContext.TestEntities.Add(new TestEntity { Name = "Entity 2" });
        await _dbContext.SaveChangesAsync();

        // Act
        var items = new List<TestEntity>();
        await foreach (var item in _repository.GetAllAsyncEnumerable())
        {
            items.Add(item);
        }

        // Assert
        items.Should().HaveCount(2);
    }
}
