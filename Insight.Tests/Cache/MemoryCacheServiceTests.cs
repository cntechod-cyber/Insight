using FluentAssertions;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Cache;

/// <summary>
/// MemoryCacheService 单元测试。
/// </summary>
public class MemoryCacheServiceTests : Shared.TestBase
{
    /// <summary>
    /// 被测缓存服务实例。
    /// </summary>
    private ICacheService _cacheService = null!;

    /// <summary>
    /// 内存缓存实例。
    /// </summary>
    private IMemoryCache _memoryCache = null!;

    /// <summary>
    /// 日志记录器模拟对象。
    /// </summary>
    private Mock<ILogger<MemoryCacheService>> _mockLogger = null!;

    [SetUp]
    public void Setup()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _mockLogger = CreateMockLogger<MemoryCacheService>();
        _cacheService = new MemoryCacheService(_memoryCache, _mockLogger.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _memoryCache?.Dispose();
    }

    /// <summary>
    /// 测试使用有效的值设置缓存后，能够正确获取该值。
    /// </summary>
    [Test]
    public async Task SetAsync_WithValidValue_ShouldStoreValue()
    {
        // Arrange
        const string key = "test_key";
        const string value = "test_value";

        // Act
        await _cacheService.SetAsync(key, value);
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().Be(value);
    }

    /// <summary>
    /// 测试获取不存在的缓存键应返回 null。
    /// </summary>
    [Test]
    public async Task GetAsync_WithNonexistentKey_ShouldReturnNull()
    {
        // Arrange
        const string key = "nonexistent_key";

        // Act
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// 测试删除缓存后，再获取应返回 null。
    /// </summary>
    [Test]
    public async Task RemoveAsync_WithExistingKey_ShouldRemoveValue()
    {
        // Arrange
        const string key = "test_key";
        const string value = "test_value";
        await _cacheService.SetAsync(key, value);

        // Act
        await _cacheService.RemoveAsync(key);
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// 测试检查存在的缓存键应返回 true。
    /// </summary>
    [Test]
    public async Task ExistsAsync_WithExistingKey_ShouldReturnTrue()
    {
        // Arrange
        const string key = "test_key";
        const string value = "test_value";
        await _cacheService.SetAsync(key, value);

        // Act
        var result = await _cacheService.ExistsAsync(key);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// 测试检查不存在的缓存键应返回 false。
    /// </summary>
    [Test]
    public async Task ExistsAsync_WithNonexistentKey_ShouldReturnFalse()
    {
        // Arrange
        const string key = "nonexistent_key";

        // Act
        var result = await _cacheService.ExistsAsync(key);

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnDefault_When_KeyInvalid()
    {
        var result = await _cacheService.GetAsync<string>(" ");

        result.Should().BeNull();
    }

    [Test]
    public async Task Should_NotSetValue_When_KeyInvalidOrValueNull()
    {
        await _cacheService.SetAsync<string>(" ", "value");
        await _cacheService.SetAsync<string>("null-key", null!);

        var result1 = await _cacheService.GetAsync<string>(" ");
        var result2 = await _cacheService.GetAsync<string>("null-key");

        result1.Should().BeNull();
        result2.Should().BeNull();
    }

    [Test]
    public async Task Should_NotRemove_When_KeyInvalid()
    {
        await _cacheService.RemoveAsync(" ");

        var exists = await _cacheService.ExistsAsync(" ");

        exists.Should().BeFalse();
    }

    /// <summary>
    /// 测试设置空值应不缓存。
    /// </summary>
    [Test]
    public async Task SetAsync_WithNullValue_ShouldNotCache()
    {
        // Arrange
        const string key = "test_key";
        string? value = null;

        // Act
        await _cacheService.SetAsync(key, value);
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// 测试使用无效的键（空字符串）应不缓存。
    /// </summary>
    [Test]
    public async Task SetAsync_WithEmptyKey_ShouldNotCache()
    {
        // Arrange
        const string key = "";
        const string value = "test_value";

        // Act
        await _cacheService.SetAsync(key, value);
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// 测试不同类型的值存储和获取。
    /// </summary>
    [Test]
    public async Task SetAsync_WithDifferentTypes_ShouldStoreAndRetrieveCorrectly()
    {
        // Arrange
        const string intKey = "int_key";
        const int intValue = 42;
        const string boolKey = "bool_key";
        const bool boolValue = true;

        // Act
        await _cacheService.SetAsync(intKey, intValue);
        await _cacheService.SetAsync(boolKey, boolValue);

        var intResult = await _cacheService.GetAsync<int>(intKey);
        var boolResult = await _cacheService.GetAsync<bool>(boolKey);

        // Assert
        intResult.Should().Be(intValue);
        boolResult.Should().Be(boolValue);
    }
}
