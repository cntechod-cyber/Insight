# AGENTS.md - Developer Guide for Insight

## Project Overview

Insight is a .NET 10 solution:
- `Insight.Web` - ASP.NET Core Razor Pages
- `Insight.Application` - Application layer
- `Insight.Infrastructure` - Infrastructure implementations
- `Insight.Models` - Domain models and DTOs
- `Insight.Shared` - Shared utilities
- `Insight.Tests` - Unit and integration tests

## Build Commands

```bash
dotnet build                           # Build entire solution
dotnet build -c Release                # Release mode
dotnet clean && dotnet build          # Clean and rebuild
```

## Test Commands

```bash
dotnet test                                    # Run all tests
dotnet test --filter "FullyQualifiedName~Test" # Run single test
dotnet test -v detailed                        # Detailed output
dotnet test --collect:"XPlat Code Coverage"   # With coverage
```

## Code Style Guidelines

### General
- .NET 10, C# 12+, Implicit Usings enabled, Nullable enabled

### File Organization (强制要求)
- **One class per file**: 每个类、接口、枚举必须独立文件
- Interface: `I` 开头，如 `ILicenseRepository.cs`
- Abstract: `Base` 开头，如 `BaseEntity.cs`

### Directory Structure (强制要求)

**分层目录原则**: 接口、实现类、枚举、数据模型必须按类型分别存放，禁止混合放置

| 类型 | 目录 | 示例 |
|------|------|------|
| 接口 | `Interfaces/` | `ILicenseRepository.cs` |
| 实现类 | `Services/` 或 `Repositories/` | `LicenseRepository.cs` |
| 枚举 | `Enums/` | `LicenseStatus.cs` |
| 实体/数据模型 | `Entities/` 或 `Models/` | `License.cs` |
| DTO | `DTOs/` | `LicenseDto.cs` |
| 命令 | `Commands/` | `ActivateLicenseCommand.cs` |
| 查询 | `Queries/` | `GetLicenseQuery.cs` |

**错误示例** (禁止):
```
Domain/
├── License.cs           # 实体
├── LicenseStatus.cs     # 枚举
└── ILicenseRepository.cs # 接口  ❌ 混合存放
```

**正确示例**:
```
Domain/
├── Entities/
│   └── License.cs
├── Enums/
│   └── LicenseStatus.cs
└── Interfaces/
    └── ILicenseRepository.cs
```

**实现类单独目录**:
```
Infrastructure/
├── Interfaces/
│   └── ILicenseRepository.cs    # 接口定义
└── Repositories/
    └── LicenseRepository.cs     # 实现类单独存放
```

### File Independence (强制要求)

- **一个文件一个类型**: 每个 `.cs` 文件只包含一个类、接口、枚举或记录
- **文件即类型**: 类型名必须与文件名完全一致
- **禁止部分类分散**: 如需拆分类，使用静态类/扩展方法而非 partial class
- **嵌套类型独立**: 嵌套类、嵌套枚举必须提取为独立文件

**正确**:
```csharp
// File: LicenseStatus.cs
public enum LicenseStatus { Pending, Active, Expired }

// File: ILicenseRepository.cs
public interface ILicenseRepository { }
```

**错误**:
```csharp
// File: License.cs (禁止将多个类型放在一起)
public enum LicenseStatus { Pending, Active, Expired }
public interface ILicenseRepository { }
public class License { }
```

### Namespace
`CompanyName.ProjectName.FeatureName`: `Insight.Application.Commands`, `Insight.Domain.Entities`

### Naming Conventions

| Element | Convention | Example |
|---------|------------|---------|
| Classes | PascalCase | `HomeController` |
| Methods | PascalCase | `GetUserById()` |
| Properties | PascalCase | `RequestId` |
| Parameters | camelCase | `builder` |
| Private fields | _camelCase | `_logger` |
| Interfaces | I + PascalCase | `IUserService` |
| Constants | PascalCase | `MaxRetryCount` |
| Enum values | PascalCase | `Active` |

### Import Order
1. System (`System.*`)
2. Microsoft (`Microsoft.*`)
3. Third-party
4. Project namespaces

### Formatting
- Indentation: 4 spaces
- Braces: Allman style (opening brace on new line)
- Line length: 120 characters max
- UTF-8 with BOM
- **方法签名**: 包含泛型约束的方法签名必须在一行内完成，禁止换行

```csharp
// 正确
public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class

// 错误
public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
    where TEvent : class
```

### Comments (强制要求)

**XML 文档注释**: 所有公共成员必须中文 XML 注释，禁止仅使用 `<inheritdoc/>`

```csharp
/// <summary>
/// 激活授权，将授权绑定到指定硬件并设置激活时间。
/// </summary>
/// <param name="hardwareFingerprint">硬件指纹标识</param>
/// <returns>激活结果</returns>
Task<ActivateResult> ActivateAsync(string hardwareFingerprint);
```

**接口方法也必须有完整注释**:
```csharp
/// <summary>
/// 异步发布事件到所有已注册的事件处理器。
/// </summary>
/// <typeparam name="TEvent">事件类型</typeparam>
/// <param name="event">要发布的事件对象</param>
/// <param name="cancellationToken">取消令牌</param>
/// <returns>表示异步操作的任务</returns>
Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class;
```

**字段注释**: 所有私有字段必须中文注释

```csharp
/// <summary>
/// 授权仓储接口，封装授权数据的持久化操作。
/// </summary>
private readonly ILicenseRepository _licenseRepository;

/// <summary>
/// 日志记录器，用于输出操作日志。
/// </summary>
private readonly ILogger<LicenseService> _logger;
```

**逻辑注释**: 复杂业务逻辑使用 `//` 或 `/* */`

```csharp
// 检查授权状态是否允许激活（仅 Pending 和 Active 可激活）
if (license.Status != LicenseStatus.Pending) { }

// TODO: 未来版本需要支持离线激活功能
// FIXME: 当前实现存在并发问题
```

### Type Guidelines
- Use explicit types unless inference improves readability
- Prefer `var` for complex generic types
- Use records for immutable data objects
- Use nullable reference types (`string?`) when value can be null

### Error Handling
- Use exceptions for exceptional conditions, not control flow
- Include meaningful messages
- Log exceptions before re-throwing

### Async/Await
- Use async/await for I/O-bound operations
- Name async methods with `Async` suffix
- Return `Task<T>` from async methods
- Avoid `.Result` or `.GetAwaiter().GetResult()`

### Property Patterns
```csharp
public string Name { get; }                    // Read-only
public string Name { get; private set; }       // Private setter
public bool IsValid => !string.IsNullOrEmpty(Name); // Expression-bodied
```

### Testing Guidelines
- Use NUnit as the testing framework (xUnit.v3 does NOT support .NET 10)
- Name test classes with `Tests` suffix
- Name test methods: `Should_ExpectedBehavior_When_Condition`
- Use Arrange-Act-Assert pattern

## Known Issues
- No global.json specifying SDK version
- No .editorconfig for code style
- No linting tools configured

## Configuration
- `appsettings.json`: Default configuration
- `appsettings.Development.json`: Development settings
