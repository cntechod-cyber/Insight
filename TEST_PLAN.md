# 基础组件测试补充计划

## 📋 优先级排序

### 🔴 P0 - 必须补充（本周）
1. `MemoryCacheServiceTests` - 缓存是核心基础组件
2. `EventPublisherTests` - 事件系统是架构关键
3. `BusinessExceptionTests` - 异常处理必须有测试

### 🟡 P1 - 应该补充（本周末）
4. `RepositoryTests` - 数据访问层核心
5. `UnitOfWorkTests` - 事务管理核心
6. `ResultTests` - 操作结果处理

### 🟢 P2 - 可以补充（下周）
7. `PaginationTests` - 分页功能
8. `StringExtensionsTests` - 字符串扩展
9. `EnumerableExtensionsTests` - 集合扩展

---

## 🧪 测试文件模板与建议

### 1. MemoryCacheServiceTests

**文件位置**: `Insight.Tests/Cache/MemoryCacheServiceTests.cs`

**测试场景清单**:
```csharp
// 正常场景
- GetAsync_WithValidKey_ShouldReturnValue()
- SetAsync_WithValidData_ShouldCacheValue()
- RemoveAsync_WithValidKey_ShouldRemoveValue()
- ExistsAsync_WithExistingKey_ShouldReturnTrue()

// 边界场景
- GetAsync_WithNonexistentKey_ShouldReturnNull()
- SetAsync_WithNullValue_ShouldNotCache()
- RemoveAsync_WithNonexistentKey_ShouldNotThrow()
- ExistsAsync_WithNonexistentKey_ShouldReturnFalse()

// 过期场景
- SetAsync_WithExpiry_ShouldExpireAfterTime()
- SetAsync_WithoutExpiry_ShouldUseSlidingExpiration()

// 参数验证
- GetAsync_WithNullKey_ShouldReturnNull()
- SetAsync_WithEmptyKey_ShouldNotCache()
- RemoveAsync_WithWhitespaceKey_ShouldNotThrow()
```

**使用 Moq 的建议**:
```csharp
[SetUp]
public void Setup()
{
    var cache = new MemoryCache(new MemoryCacheOptions());
    var logger = new Mock<ILogger<MemoryCacheService>>();
    _cacheService = new MemoryCacheService(cache, logger.Object);
}
```

---

### 2. EventPublisherTests

**文件位置**: `Insight.Tests/Events/EventPublisherTests.cs`

**测试场景清单**:
```csharp
// 发布场景
- PublishAsync_WithValidEvent_ShouldPublish()
- PublishAndWaitAsync_WithValidEvent_ShouldWaitForHandlers()

// 处理器执行
- PublishAsync_WithMultipleHandlers_ShouldExecuteAll()
- PublishAndWaitAsync_WithFailingHandler_ShouldContinueOthers()

// 参数验证
- PublishAsync_WithNullEvent_ShouldThrowArgumentNullException()
- PublishAndWaitAsync_WithNullEvent_ShouldThrowArgumentNullException()

// 异常处理
- PublishAsync_WithHandlerException_ShouldLogAndContinue()
- PublishAndWaitAsync_WithHandlerException_ShouldLogAndThrow()

// 日志验证
- PublishAsync_ShouldLogEventPublished()
```

**使用 Moq 的建议**:
```csharp
[SetUp]
public void Setup()
{
    _serviceProvider = new Mock<IServiceProvider>();
    var logger = new Mock<ILogger<EventPublisher>>();
    _eventPublisher = new EventPublisher(_serviceProvider.Object, logger.Object);
}
```

---

### 3. BusinessExceptionTests

**文件位置**: `Insight.Tests/Exceptions/BusinessExceptionTests.cs`

**测试场景清单**:
```csharp
// 构造函数
- Constructor_WithMessageAndErrorCode_ShouldSetProperties()
- Constructor_WithInnerException_ShouldPreserveInnerException()
- Constructor_WithData_ShouldPopulateDataDictionary()

// 属性验证
- ErrorCode_ShouldMatchConstructorParameter()
- Message_ShouldMatchConstructorParameter()
- Data_ShouldBeImmutable()

// 数据操作
- Data_ShouldAllowAddingCustomData()
- Data_ShouldSupportMultipleEntries()
```

---

### 4. RepositoryTests

**文件位置**: `Insight.Tests/Repositories/RepositoryTests.cs`

**关键点**:
- 使用 InMemory DbContext 进行测试
- 测试 EF Core 集成
- 验证异步操作

**测试场景清单**:
```csharp
// CRUD 操作
- GetByIdAsync_WithExistingId_ShouldReturnEntity()
- GetAllAsync_ShouldReturnAllEntities()
- AddAsync_ShouldAddEntity()
- UpdateAsync_ShouldUpdateEntity()
- DeleteAsync_ShouldDeleteEntity()
- DeleteByIdAsync_ShouldDeleteByPrimaryKey()

// 查询操作
- GetPagedAsync_ShouldReturnPaginatedResult()
- ExistsAsync_WithExistingId_ShouldReturnTrue()
- CountAsync_ShouldReturnCorrectCount()

// 异步枚举
- GetAllAsyncEnumerable_ShouldReturnAsyncEnumerable()
```

**InMemory DbContext 设置**:
```csharp
[SetUp]
public void Setup()
{
    var options = new DbContextOptionsBuilder<TestDbContext>()
        .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
        .Options;
    
    _context = new TestDbContext(options);
    _repository = new Repository<TestEntity, int>(_context);
}
```

---

### 5. UnitOfWorkTests

**文件位置**: `Insight.Tests/UnitOfWork/UnitOfWorkTests.cs`

**测试场景清单**:
```csharp
// 事务管理
- CommitAsync_ShouldSaveChangesToDatabase()
- RollbackAsync_ShouldDiscardChanges()

// 仓储获取
- GetRepository_ShouldReturnRepository()
- GetRepository_ShouldCacheRepository()
- GetRepository_MultipleCallsWithSameType_ShouldReturnSameInstance()

// 集成测试
- AddAndCommit_ShouldPersistEntity()
- RollbackAfterAdd_ShouldNotPersistEntity()
```

---

### 6. ResultTests

**文件位置**: `Insight.Tests/Results/ResultTests.cs`

**测试场景清单**:
```csharp
// 成功结果
- Success_ShouldSetIsSuccessTrue()
- Success_ShouldPopulateValue()

// 失败结果
- Fail_ShouldSetIsSuccessFalse()
- Fail_ShouldPopulateErrorMessage()
- Fail_ShouldPopulateErrorCode()

// 隐式转换
- ImplicitOperator_ShouldConvertToValue()
- ImplicitOperator_WithNull_ShouldReturnNull()

// 工厂方法
- SuccessFactory_ShouldCreateSuccessResult()
- FailFactory_ShouldCreateFailureResult()
```

---

## 💾 数据库上下文模型（用于测试）

**文件位置**: `Insight.Tests/Shared/TestDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;

namespace Insight.Tests.Shared
{
    /// <summary>
    /// 用于测试的数据库上下文。
    /// </summary>
    public class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) 
            : base(options)
        {
        }

        public DbSet<TestEntity> TestEntities { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<TestEntity>(builder =>
            {
                builder.HasKey(e => e.Id);
                builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
                builder.Property(e => e.CreatedAt).IsRequired();
            });
        }
    }

    /// <summary>
    /// 用于测试的实体。
    /// </summary>
    public class TestEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
```

---

## 🧬 测试基类模板

**文件位置**: `Insight.Tests/Shared/TestBase.cs`

```csharp
using NUnit.Framework;
using Microsoft.Extensions.Logging;
using Moq;

namespace Insight.Tests.Shared
{
    /// <summary>
    /// 测试基类，提供通用的测试设置和工具方法。
    /// </summary>
    public abstract class TestBase
    {
        /// <summary>
        /// 创建日志记录器的模拟对象。
        /// </summary>
        protected Mock<ILogger<T>> CreateMockLogger<T>()
        {
            return new Mock<ILogger<T>>();
        }

        /// <summary>
        /// 断言两个值相等。
        /// </summary>
        protected void AssertEqual<T>(T expected, T actual, string? message = null)
        {
            Assert.That(actual, Is.EqualTo(expected), message);
        }

        /// <summary>
        /// 异步延迟。
        /// </summary>
        protected async Task DelayAsync(int milliseconds = 100)
        {
            await Task.Delay(milliseconds);
        }
    }
}
```

---

## 🚀 实施步骤

1. **创建基础设施**（第1步）
   ```
   Insight.Tests/
   ├── Shared/
   │   ├── TestBase.cs
   │   └── TestDbContext.cs
   ```

2. **创建高优先级测试**（第2步）
   ```
   Insight.Tests/
   ├── Cache/
   │   └── MemoryCacheServiceTests.cs
   ├── Events/
   │   └── EventPublisherTests.cs
   └── Exceptions/
       └── BusinessExceptionTests.cs
   ```

3. **创建中优先级测试**（第3步）
   ```
   Insight.Tests/
   ├── Repositories/
   │   └── RepositoryTests.cs
   ├── UnitOfWork/
   │   └── UnitOfWorkTests.cs
   └── Results/
       └── ResultTests.cs
   ```

4. **运行并验证**
   ```powershell
   dotnet test --collect:"XPlat Code Coverage"
   ```

---

## 📊 预期测试覆盖率目标

| 组件 | 目标覆盖率 | 当前 | 目标 |
|------|-----------|------|------|
| Cache | 90% | 0% | ✅ |
| Events | 90% | 0% | ✅ |
| Repositories | 85% | 0% | ✅ |
| UnitOfWork | 85% | 0% | ✅ |
| Results | 95% | 0% | ✅ |
| Exceptions | 80% | 0% | ✅ |
| **总体** | **85%** | **25%** | ✅ |

---

**更新日期**: 2026年2月28日
