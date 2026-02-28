# 缺失基础组件实现建议

## 概览

本文档提供了 Insight 项目应该补充的关键基础组件的设计和实现建议。

---

## 🏗️ 关键缺失组件详解与实现方案

### 1. 数据验证框架 (Validation Service)

**优先级**: 🔴 P0（必须实现）  
**影响**: 应用层业务逻辑验证的基础  
**估算工作量**: 2-3 天

#### 为什么需要？
- 集中管理业务逻辑验证
- 支持异步验证（如数据库唯一性检查）
- 易于扩展和重用
- 支持多语言错误消息

#### 建议设计方案

```
Insight.Shared/
└── Validation/
    ├── Interfaces/
    │   ├── IValidator.cs
    │   ├── IValidationResult.cs
    │   ├── IValidationError.cs
    │   └── IValidationRuleBuilder.cs
    ├── Models/
    │   ├── ValidationResult.cs
    │   ├── ValidationError.cs
    │   └── ValidationContext.cs
    └── Abstracts/
        └── ValidatorBase.cs
```

#### 核心接口定义

```csharp
// IValidationError.cs
public interface IValidationError
{
    /// <summary>
    /// 验证字段名称。
    /// </summary>
    string FieldName { get; }

    /// <summary>
    /// 错误消息。
    /// </summary>
    string Message { get; }

    /// <summary>
    /// 错误代码。
    /// </summary>
    string ErrorCode { get; }
}

// IValidationResult.cs
public interface IValidationResult
{
    /// <summary>
    /// 验证是否通过。
    /// </summary>
    bool IsValid { get; }

    /// <summary>
    /// 验证错误列表。
    /// </summary>
    IReadOnlyList<IValidationError> Errors { get; }
}

// IValidator.cs
public interface IValidator<in T> where T : class
{
    /// <summary>
    /// 同步验证对象。
    /// </summary>
    /// <param name="instance">要验证的对象</param>
    /// <returns>验证结果</returns>
    IValidationResult Validate(T instance);

    /// <summary>
    /// 异步验证对象。
    /// </summary>
    /// <param name="instance">要验证的对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>验证结果</returns>
    Task<IValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default);
}

// IValidationRuleBuilder.cs
public interface IValidationRuleBuilder<T> where T : class
{
    /// <summary>
    /// 添加必需字段验证。
    /// </summary>
    IValidationRuleBuilder<T> Required(
        Expression<Func<T, object?>> property,
        string? errorMessage = null);

    /// <summary>
    /// 添加长度验证。
    /// </summary>
    IValidationRuleBuilder<T> Length(
        Expression<Func<T, string?>> property,
        int min,
        int max,
        string? errorMessage = null);

    /// <summary>
    /// 添加范围验证。
    /// </summary>
    IValidationRuleBuilder<T> Range<TProperty>(
        Expression<Func<T, TProperty>> property,
        TProperty min,
        TProperty max,
        string? errorMessage = null)
        where TProperty : IComparable<TProperty>;

    /// <summary>
    /// 添加正则表达式验证。
    /// </summary>
    IValidationRuleBuilder<T> Regex(
        Expression<Func<T, string?>> property,
        string pattern,
        string? errorMessage = null);

    /// <summary>
    /// 添加自定义验证规则。
    /// </summary>
    IValidationRuleBuilder<T> Custom(
        Func<T, bool> predicate,
        string fieldName,
        string errorMessage);

    /// <summary>
    /// 添加异步自定义验证规则。
    /// </summary>
    IValidationRuleBuilder<T> CustomAsync(
        Func<T, CancellationToken, Task<bool>> predicate,
        string fieldName,
        string errorMessage);

    /// <summary>
    /// 构建验证器。
    /// </summary>
    IValidator<T> Build();
}
```

#### 实现示例

```csharp
// ValidatorBase.cs - 基类实现
public abstract class ValidatorBase<T> : IValidator<T> where T : class
{
    /// <summary>
    /// 验证规则列表。
    /// </summary>
    protected List<Func<T, IValidationResult>> Rules { get; } = new();

    /// <summary>
    /// 异步验证规则列表。
    /// </summary>
    protected List<Func<T, CancellationToken, Task<IValidationResult>>> AsyncRules { get; } = new();

    public IValidationResult Validate(T instance)
    {
        if (instance == null)
            throw new ArgumentNullException(nameof(instance));

        var errors = new List<IValidationError>();

        foreach (var rule in Rules)
        {
            var result = rule(instance);
            if (!result.IsValid)
            {
                errors.AddRange(result.Errors);
            }
        }

        return new ValidationResult(errors);
    }

    public async Task<IValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default)
    {
        var errors = new List<IValidationError>();

        // 同步验证
        var syncResult = Validate(instance);
        errors.AddRange(syncResult.Errors);

        // 异步验证
        foreach (var asyncRule in AsyncRules)
        {
            var result = await asyncRule(instance, cancellationToken);
            if (!result.IsValid)
            {
                errors.AddRange(result.Errors);
            }
        }

        return new ValidationResult(errors);
    }
}
```

#### 使用示例

```csharp
// UserValidator.cs
public class UserValidator : ValidatorBase<User>
{
    private readonly IUserRepository _userRepository;

    public UserValidator(IUserRepository userRepository)
    {
        _userRepository = userRepository;

        // 添加同步验证规则
        Rules.Add(user =>
        {
            var errors = new List<IValidationError>();

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                errors.Add(new ValidationError("Email", "邮箱不能为空", "REQUIRED"));
            }

            if (!user.Email?.Contains("@") ?? false)
            {
                errors.Add(new ValidationError("Email", "邮箱格式无效", "INVALID_EMAIL"));
            }

            return new ValidationResult(errors);
        });

        // 添加异步验证规则
        AsyncRules.Add(async (user, ct) =>
        {
            var exists = await _userRepository.ExistsByEmailAsync(user.Email, ct);
            if (exists)
            {
                var error = new ValidationError("Email", "邮箱已被使用", "EMAIL_TAKEN");
                return new ValidationResult(new[] { error });
            }

            return new ValidationResult(new List<IValidationError>());
        });
    }
}

// 使用
var validator = new UserValidator(userRepository);
var result = await validator.ValidateAsync(user);

if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"{error.FieldName}: {error.Message} ({error.ErrorCode})");
    }
}
```

---

### 2. 配置管理服务 (Configuration Provider)

**优先级**: 🔴 P0（必须实现）  
**影响**: 应用配置的类型安全和验证  
**估算工作量**: 1-2 天

#### 为什么需要？
- 类型安全的配置访问
- 配置验证和默认值
- 易于测试和模拟
- 减少魔术字符串

#### 建议设计方案

```
Insight.Shared/
└── Configuration/
    ├── Interfaces/
    │   ├── IConfigurationProvider.cs
    │   └── IConfigurationValidator.cs
    ├── Models/
    │   └── ConfigurationOptions.cs
    └── Implementations/
        └── ConfigurationProvider.cs
```

#### 核心接口定义

```csharp
// IConfigurationProvider.cs
public interface IConfigurationProvider
{
    /// <summary>
    /// 获取配置选项。
    /// </summary>
    /// <typeparam name="TOptions">选项类型</typeparam>
    /// <param name="sectionName">配置节名称</param>
    /// <returns>配置选项实例</returns>
    TOptions GetOptions<TOptions>(string sectionName) where TOptions : class;

    /// <summary>
    /// 尝试获取配置选项。
    /// </summary>
    /// <typeparam name="TOptions">选项类型</typeparam>
    /// <param name="sectionName">配置节名称</param>
    /// <param name="options">配置选项输出</param>
    /// <returns>是否获取成功</returns>
    bool TryGetOptions<TOptions>(string sectionName, out TOptions? options) where TOptions : class;

    /// <summary>
    /// 获取单个配置值。
    /// </summary>
    /// <param name="key">配置键</param>
    /// <returns>配置值</returns>
    string? GetValue(string key);
}

// IConfigurationValidator.cs
public interface IConfigurationValidator<in TOptions> where TOptions : class
{
    /// <summary>
    /// 验证配置选项。
    /// </summary>
    /// <param name="options">配置选项</param>
    /// <returns>验证错误列表</returns>
    IEnumerable<string> Validate(TOptions options);
}
```

#### 实现示例

```csharp
// ConfigurationProvider.cs
public class ConfigurationProvider : IConfigurationProvider
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ConfigurationProvider> _logger;

    public ConfigurationProvider(IConfiguration configuration, ILogger<ConfigurationProvider> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger;
    }

    public TOptions GetOptions<TOptions>(string sectionName) where TOptions : class
    {
        if (string.IsNullOrWhiteSpace(sectionName))
            throw new ArgumentNullException(nameof(sectionName));

        var options = _configuration.GetSection(sectionName).Get<TOptions>()
            ?? throw new InvalidOperationException($"配置节 '{sectionName}' 不存在或无法解析为 {typeof(TOptions).Name}");

        _logger.LogInformation("成功加载配置: {SectionName}", sectionName);
        return options;
    }

    public bool TryGetOptions<TOptions>(string sectionName, out TOptions? options) where TOptions : class
    {
        try
        {
            options = GetOptions<TOptions>(sectionName);
            return true;
        }
        catch
        {
            options = null;
            return false;
        }
    }

    public string? GetValue(string key)
    {
        return _configuration[key];
    }
}
```

#### 配置选项示例

```csharp
// CacheOptions.cs
public class CacheOptions
{
    /// <summary>
    /// 默认过期时间（分钟）。
    /// </summary>
    public int DefaultExpirationMinutes { get; set; } = 30;

    /// <summary>
    /// 最大缓存大小（MB）。
    /// </summary>
    public int MaxCacheSizeInMb { get; set; } = 100;

    /// <summary>
    /// 是否启用分布式缓存。
    /// </summary>
    public bool EnableDistributedCache { get; set; } = false;

    /// <summary>
    /// Redis 连接字符串。
    /// </summary>
    public string? RedisConnectionString { get; set; }
}

// DatabaseOptions.cs
public class DatabaseOptions
{
    /// <summary>
    /// 数据库连接字符串。
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用查询日志。
    /// </summary>
    public bool EnableQueryLogging { get; set; } = false;

    /// <summary>
    /// 命令超时时间（秒）。
    /// </summary>
    public int CommandTimeoutSeconds { get; set; } = 30;
}
```

#### 依赖注入注册

```csharp
// Program.cs
services.Configure<CacheOptions>(
    configuration.GetSection("Cache"));
services.Configure<DatabaseOptions>(
    configuration.GetSection("Database"));

services.AddScoped<IConfigurationProvider, ConfigurationProvider>();

// appsettings.json
{
  "Cache": {
    "DefaultExpirationMinutes": 30,
    "MaxCacheSizeInMb": 100,
    "EnableDistributedCache": false
  },
  "Database": {
    "ConnectionString": "Server=...",
    "EnableQueryLogging": false,
    "CommandTimeoutSeconds": 30
  }
}
```

---

### 3. 序列化服务 (Serialization Service)

**优先级**: 🟡 P1（应该实现）  
**影响**: 数据序列化和反序列化的统一管理  
**估算工作量**: 1 天

#### 为什么需要？
- 统一的序列化策略
- 易于更换序列化框架
- 支持自定义序列化行为
- 处理日期格式、枚举等特殊类型

#### 核心接口定义

```csharp
// ISerializationService.cs
public interface ISerializationService
{
    /// <summary>
    /// 序列化对象为 JSON 字符串。
    /// </summary>
    /// <typeparam name="T">对象类型</typeparam>
    /// <param name="obj">要序列化的对象</param>
    /// <returns>JSON 字符串</returns>
    string Serialize<T>(T obj) where T : class;

    /// <summary>
    /// 将 JSON 字符串反序列化为对象。
    /// </summary>
    /// <typeparam name="T">对象类型</typeparam>
    /// <param name="json">JSON 字符串</param>
    /// <returns>反序列化的对象</returns>
    T? Deserialize<T>(string json) where T : class;

    /// <summary>
    /// 检查字符串是否为有效的 JSON。
    /// </summary>
    /// <param name="json">JSON 字符串</param>
    /// <returns>是否为有效的 JSON</returns>
    bool IsValidJson(string json);
}
```

#### 实现示例

```csharp
// SerializationService.cs
public class SerializationService : ISerializationService
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        Converters =
        {
            new JsonStringEnumConverter(),
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    private readonly ILogger<SerializationService> _logger;

    public SerializationService(ILogger<SerializationService> logger)
    {
        _logger = logger;
    }

    public string Serialize<T>(T obj) where T : class
    {
        if (obj == null)
            throw new ArgumentNullException(nameof(obj));

        try
        {
            var json = JsonSerializer.Serialize(obj, DefaultOptions);
            _logger.LogDebug("成功序列化对象: {Type}", typeof(T).Name);
            return json;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "序列化失败: {Type}", typeof(T).Name);
            throw;
        }
    }

    public T? Deserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        try
        {
            var obj = JsonSerializer.Deserialize<T>(json, DefaultOptions);
            _logger.LogDebug("成功反序列化对象: {Type}", typeof(T).Name);
            return obj;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "反序列化失败: {Type}", typeof(T).Name);
            throw;
        }
    }

    public bool IsValidJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        json = json.Trim();
        return (json.StartsWith("{") && json.EndsWith("}")) ||
               (json.StartsWith("[") && json.EndsWith("]"));
    }
}
```

---

### 4. 统一日志服务 (Logging Service)

**优先级**: 🟡 P1（应该实现）  
**影响**: 日志管理的统一性  
**估算工作量**: 1 天

#### 核心接口定义

```csharp
// ILoggingService.cs
public interface ILoggingService
{
    /// <summary>
    /// 记录调试级别日志。
    /// </summary>
    void LogDebug(string message, params object?[] args);

    /// <summary>
    /// 记录信息级别日志。
    /// </summary>
    void LogInformation(string message, params object?[] args);

    /// <summary>
    /// 记录警告级别日志。
    /// </summary>
    void LogWarning(string message, params object?[] args);

    /// <summary>
    /// 记录错误级别日志。
    /// </summary>
    void LogError(Exception? ex, string message, params object?[] args);

    /// <summary>
    /// 记录严重错误日志。
    /// </summary>
    void LogCritical(Exception? ex, string message, params object?[] args);
}
```

---

### 5. 文件存储服务 (File Storage Service)

**优先级**: 🟡 P1（应该实现）  
**影响**: 文件上传、存储和管理  
**估算工作量**: 2-3 天（含多个实现）

#### 核心接口定义

```csharp
// IFileStorageService.cs
public interface IFileStorageService
{
    /// <summary>
    /// 上传文件。
    /// </summary>
    /// <param name="stream">文件流</param>
    /// <param name="fileName">文件名</param>
    /// <param name="contentType">内容类型</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件 URL 或路径</returns>
    Task<string> UploadAsync(Stream stream, string fileName, string? contentType = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 下载文件。
    /// </summary>
    /// <param name="path">文件路径或 URL</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件流</returns>
    Task<Stream> DownloadAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除文件。
    /// </summary>
    /// <param name="path">文件路径或 URL</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task DeleteAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// 检查文件是否存在。
    /// </summary>
    /// <param name="path">文件路径或 URL</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件是否存在</returns>
    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取文件信息。
    /// </summary>
    /// <param name="path">文件路径或 URL</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件信息</returns>
    Task<FileInfo?> GetFileInfoAsync(string path, CancellationToken cancellationToken = default);
}

// FileInfo.cs
public class FileInfo
{
    /// <summary>
    /// 文件名。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 文件大小（字节）。
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// 内容类型。
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// 创建时间。
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
```

#### 本地实现示例

```csharp
// LocalFileStorageService.cs
public class LocalFileStorageService : IFileStorageService
{
    private readonly IConfigurationProvider _configProvider;
    private readonly ILogger<LocalFileStorageService> _logger;
    private readonly string _basePath;
    private readonly string _baseUrl;

    public LocalFileStorageService(
        IConfigurationProvider configProvider,
        ILogger<LocalFileStorageService> logger)
    {
        _configProvider = configProvider;
        _logger = logger;
        
        var options = configProvider.GetOptions<FileStorageOptions>("FileStorage");
        _basePath = options.LocalBasePath ?? "./uploads";
        _baseUrl = options.BaseUrl ?? "/uploads";
        
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> UploadAsync(
        Stream stream,
        string fileName,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentNullException(nameof(fileName));

        var safeFileName = Path.GetFileNameWithoutExtensions(fileName);
        var extension = Path.GetExtension(fileName);
        var uniqueFileName = $"{safeFileName}_{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(_basePath, uniqueFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        {
            await stream.CopyToAsync(fileStream, cancellationToken);
        }

        _logger.LogInformation("文件上传成功: {FileName}", uniqueFileName);
        return $"{_baseUrl}/{uniqueFileName}";
    }

    public async Task<Stream> DownloadAsync(string path, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_basePath, path);
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"文件不存在: {path}");

        var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        return await Task.FromResult(stream);
    }

    public async Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_basePath, path);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            _logger.LogInformation("文件删除成功: {FileName}", path);
        }
        await Task.CompletedTask;
    }

    public async Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_basePath, path);
        return await Task.FromResult(File.Exists(filePath));
    }

    public async Task<FileInfo?> GetFileInfoAsync(string path, CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_basePath, path);
        if (!File.Exists(filePath))
            return null;

        var fileInfo = new System.IO.FileInfo(filePath);
        return await Task.FromResult(new FileInfo
        {
            Name = fileInfo.Name,
            Size = fileInfo.Length,
            CreatedAt = fileInfo.CreationTime,
            ContentType = GetContentType(fileInfo.Extension)
        });
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLower() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".pdf" => "application/pdf",
            ".doc" or ".docx" => "application/msword",
            _ => "application/octet-stream"
        };
    }
}
```

---

### 6. 操作审计服务 (Audit Service)

**优先级**: 🟢 P2（可选）  
**影响**: 操作追踪和审计日志  
**估算工作量**: 2-3 天

#### 核心接口定义

```csharp
// IAuditLog.cs
public interface IAuditLog
{
    /// <summary>
    /// 记录用户操作。
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="action">操作名称</param>
    /// <param name="entityType">实体类型</param>
    /// <param name="entityId">实体ID</param>
    /// <param name="changes">变更内容</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task LogAsync(
        string userId,
        string action,
        string entityType,
        string? entityId = null,
        IDictionary<string, object>? changes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取审计日志。
    /// </summary>
    /// <param name="entityType">实体类型</param>
    /// <param name="entityId">实体ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>审计日志列表</returns>
    Task<IReadOnlyList<AuditLogEntry>> GetLogsAsync(
        string entityType,
        string? entityId = null,
        CancellationToken cancellationToken = default);
}

// AuditLogEntry.cs
public class AuditLogEntry
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public Dictionary<string, object>? Changes { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

---

## 📊 实现优先级时间表

```
第 1 周（必须）:
  ├─ 数据验证框架     (2-3 天)
  ├─ 配置管理服务     (1-2 天)
  └─ 序列化服务       (1 天)

第 2 周（应该）:
  ├─ 日志服务         (1 天)
  ├─ 文件存储服务     (2-3 天)
  └─ 补充基础测试     (2-3 天)

第 3 周（可选）:
  ├─ 操作审计服务     (2-3 天)
  ├─ 分布式缓存       (2-3 天)
  └─ 邮件和短信服务   (2-3 天)
```

---

## 💾 目录结构建议

实现后的完整结构：

```
Insight.Shared/
├── Cache/
│   ├── Interfaces/
│   │   └── ICacheService.cs
│   └── Implementations/
│       └── MemoryCacheService.cs
├── Configuration/
│   ├── Interfaces/
│   │   ├── IConfigurationProvider.cs
│   │   └── IConfigurationValidator.cs
│   ├── Models/
│   │   ├── CacheOptions.cs
│   │   ├── DatabaseOptions.cs
│   │   └── FileStorageOptions.cs
│   └── Implementations/
│       └── ConfigurationProvider.cs
├── Cryptography/
├── Events/
├── Exceptions/
├── Extensions/
├── Logging/
│   ├── Interfaces/
│   │   └── ILoggingService.cs
│   └── Implementations/
│       └── LoggingService.cs
├── Pagination/
├── Repositories/
├── Results/
├── Serialization/
│   ├── Interfaces/
│   │   └── ISerializationService.cs
│   └── Implementations/
│       └── SerializationService.cs
├── Storage/
│   ├── Interfaces/
│   │   └── IFileStorageService.cs
│   ├── Models/
│   │   └── FileInfo.cs
│   └── Implementations/
│       ├── LocalFileStorageService.cs
│       └── CloudStorageService.cs
├── Time/
├── UnitOfWork/
└── Validation/
    ├── Interfaces/
    │   ├── IValidator.cs
    │   ├── IValidationResult.cs
    │   ├── IValidationError.cs
    │   └── IValidationRuleBuilder.cs
    ├── Models/
    │   ├── ValidationResult.cs
    │   ├── ValidationError.cs
    │   └── ValidationContext.cs
    └── Abstracts/
        └── ValidatorBase.cs
```

---

**文档完成日期**: 2026年2月28日
