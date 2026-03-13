# AGENTS.md - Insight 开发规范

## 构建命令

```bash
dotnet build                           # 构建整个解决方案
dotnet build -c Release                # 发布模式
dotnet clean && dotnet build          # 清空并重新构建
```

## 测试命令

```bash
dotnet test                                    # 运行所有测试
dotnet test --filter "FullyQualifiedName~Test" # 运行指定测试
dotnet test -v detailed                        # 详细输出
dotnet test --collect:"XPlat Code Coverage"   # 代码覆盖率
```

## 代码风格规范

### 基础配置

- .NET 10、C# 12+、Implicit Usings、Nullable 启用
- 命名空间：`Insight.FeatureName` 或 `Insight.Layer.FeatureName`
- 缩进：4 空格，Allman 风格
- 字符编码：UTF-8 with BOM
- 行长限制：120 字符

### 核心约束（强制要求）

#### 1. 文件独立原则 ⚡

- **一文件一类型**：每个 `.cs` 文件只包含一个类、接口、枚举或记录
- **文件名与类型一致**：类型名必须完全匹配文件名
- **禁止 partial class**：需要拆分逻辑时使用静态类或扩展方法
- **嵌套类型独立**：嵌套类、嵌套枚举必须提取为独立文件

**正确**：每个文件一个类型
```csharp
// File: LicenseStatus.cs
public enum LicenseStatus { Pending, Active, Expired }

// File: ILicenseRepository.cs
public interface ILicenseRepository { }

// File: License.cs
public class License { }
```

**错误**：禁止混合存放
```csharp
// 一个文件包含多个类型 ❌
public class License { }
public enum LicenseStatus { }
public interface ILicenseRepository { }
```

#### 2. 分层目录结构 ⚡

接口、实现、枚举、模型按类型分别存放，禁止混合。

| 类型 | 目录 | 示例 |
|-----|------|------|
| 接口 | `Interfaces/` | `ILicenseRepository.cs` |
| 实现 | `Services/` / `Repositories/` | `LicenseRepository.cs` |
| 枚举 | `Enums/` | `LicenseStatus.cs` |
| 实体 | `Entities/` | `License.cs` |
| DTO | `DTOs/` | `LicenseDto.cs` |
| 命令 | `Commands/` | `ActivateLicenseCommand.cs` |
| 查询 | `Queries/` | `GetLicenseQuery.cs` |

**错误目录结构**：
```
Domain/
├── License.cs              # 实体
├── LicenseStatus.cs        # 枚举
└── ILicenseRepository.cs   # 接口  ❌ 混合
```

**正确目录结构**：
```
Domain/
├── Entities/
│   └── License.cs
├── Enums/
│   └── LicenseStatus.cs
└── Interfaces/
    └── ILicenseRepository.cs

Infrastructure/
├── Interfaces/
│   └── ILicenseRepository.cs
└── Repositories/
    └── LicenseRepository.cs
```

#### 3. 中文注释要求 ⚡

**所有公共成员必须完整的中文 XML 注释，禁止仅用 `<inheritdoc/>`**

接口方法示例：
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

实现方法示例：
```csharp
/// <summary>
/// 激活授权，将授权绑定到指定硬件并设置激活时间。
/// </summary>
/// <param name="hardwareFingerprint">硬件指纹标识</param>
/// <returns>激活结果</returns>
public async Task<ActivateResult> ActivateAsync(string hardwareFingerprint)
{
    // 实现代码
}
```

私有字段注释：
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

业务逻辑注释（复杂逻辑必须注释）：
```csharp
// 检查授权状态是否允许激活（仅 Pending 和 Active 可激活）
if (license.Status != LicenseStatus.Active) { }

// TODO: 未来版本支持离线激活功能
// FIXME: 当前实现存在并发问题
```

#### 4. 方法签名不换行 ⚡

包含泛型约束的方法签名必须在一行内完成，禁止换行。

**正确**：
```csharp
public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class
```

**错误**：
```csharp
public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
    where TEvent : class  // ❌ 禁止换行
```

### 命名规范

| 元素 | 规范 | 示例 |
|------|------|------|
| 类 | PascalCase | `LicenseService` |
| 方法 | PascalCase | `ActivateAsync()` |
| 属性 | PascalCase | `LicenseId` |
| 参数 | camelCase | `hardwareId` |
| 私有字段 | _camelCase | `_repository` |
| 接口 | I + PascalCase | `ILicenseRepository` |
| 常数 | PascalCase | `MaxRetryCount` |
| 枚举值 | PascalCase | `Active` |

### 导入顺序

```csharp
using System;                    // System.*
using Microsoft.Extensions.DI;   // Microsoft.*
using NSubstitute;               // 第三方
using Insight.Application;       // 项目命名空间
```

## 测试规范 ⚡

**每次代码修改都必须执行测试**，确保不破坏现有功能。

```bash
# 修改前：运行相关测试
dotnet test --filter "FeatureName"

# 提交前：运行完整测试
dotnet test
```

### 测试框架与约定

- 框架：NUnit（xUnit.v3 不支持 .NET 10）
- 类命名：`{FeatureName}Tests`
- 方法命名：`Should_{ExpectedBehavior}_When_{Condition}`
- 模式：Arrange → Act → Assert

**示例**：
```csharp
[TestFixture]
public class LicenseActivationTests
{
    [Test]
    public async Task Should_ActivateLicense_When_HardwareFingerprintIsValid()
    {
        // Arrange
        var license = new License { Status = LicenseStatus.Pending };
        var fingerprint = "hardware-id-123";

        // Act
        var result = await _service.ActivateAsync(fingerprint);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(license.Status, Is.EqualTo(LicenseStatus.Active));
    }
}
```
