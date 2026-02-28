# Insight 业务中枢系统 — MVC 三层架构优化分析

> **适用架构**：经典 MVC 三层（表现层 / 业务逻辑层 / 数据访问层）  
> **文档版本**：v3.5（金融级）  
> **修订日期**：2026-02-24  
> **分析维度**：总线控制 · 职责边界 · 性能优化 · 系统容灾 · 安全设计 · 完整性保障 · 数据安全 · 业务连续性 · 审计防篡改 · 监控告警 · 合规要求 · 测试策略 · API版本管理 · 系统初始化 · 配置管理 · 分布式追踪 · 消息队列 · 缓存失效 · 数据库迁移 · 并发控制 · IP限流 · 多租户隔离 · SDK生成

---
---

## 目录

0. [核心领域模型与基础规范](#0-核心领域模型与基础规范)【v3.3 新增】
1. [现状评估](#1-现状评估)
2. [总线控制机制（MediatR Pipeline）](#2-总线控制机制mediatr-pipeline)
   - [2.8 组件热插拔设计](#28-组件热插拔设计)
3. [职责边界划分](#3-职责边界划分)
4. [性能优化](#4-性能优化)
   - [4.6 CQRS 读写分离](#46-cqrs-读写分离)
   - [4.7 缓存预热与自适应-ttl](#47-缓存预热与自适应-ttl)
   - [4.8 慢查询监控](#48-慢查询监控)
5. [系统容灾](#5-系统容灾)
6. [系统安全性设计](#6-系统安全性设计)
   - [6.5 JWT 黑名单机制](#65-jwt-黑名单机制)
   - [6.6 设备指纹绑定](#66-设备指纹绑定)
   - [6.7 云原生硬件绑定](#67-云原生硬件绑定)
7. [系统自身完整性保障](#7-系统自身完整性保障)
8. [数据安全设计](#8-数据安全设计)
   - [8.3.4 分级加密方案](#834-分级加密方案)
9. [业务连续性计划（BCP/DR）](#9-业务连续性计划bcpdr)
10. [审计日志防篡改机制](#10-审计日志防篡改机制)
    - [10.9 区块链审计锚定](#109-区块链审计锚定)
11. [监控告警机制](#11-监控告警机制)
    - [11.4 告警通知渠道](#114-告警通知渠道)
    - [11.5 告警收敛与抑制](#115-告警收敛与抑制)
    - [11.6 监控仪表盘](#116-监控仪表盘)
    - [11.7 智能告警降噪](#117-智能告警降噪)
    - [11.8 SLO 与告警闭环](#118-slo-与告警闭环)
12. [合规要求](#12-合规要求)
    - [12.4 GDPR（通用数据保护条例）](#124-gdpr通用数据保护条例)
    - [12.5 数据出境安全评估（适用跨境金融）](#125-数据出境安全评估适用跨境金融)
    - [12.6 合规检查清单](#126-合规检查清单)
    - [12.7 定期合规评估](#127-定期合规评估)
13. [测试策略](#13-测试策略)
    - [13.1 测试金字塔](#131-测试金字塔)
    - [13.2 单元测试规范](#132-单元测试规范)
    - [13.3 集成测试规范](#133-集成测试规范)
    - [13.4 E2E 测试规范](#134-e2e-测试规范)
    - [13.5 测试基础设施](#135-测试基础设施)
    - [13.6 契约测试](#136-契约测试)
    - [13.7 混沌工程](#137-混沌工程)
14. [API 版本管理](#14-api-版本管理)
    - [14.1 版本策略](#141-版本策略)
    - [14.2 URL 版本实现](#142-url-版本实现)
    - [14.3 版本废弃策略](#143-版本废弃策略)
15. [系统初始化与启动时序](#15-系统初始化与启动时序)
    - [15.1 启动阶段划分](#151-启动阶段划分)
    - [15.2 启动检查器实现](#152-启动检查器实现)
    - [15.3 依赖健康就绪](#153-依赖健康就绪)
    - [15.4 优雅启动](#154-优雅启动)
16. [配置管理方案](#16-配置管理方案)
    - [16.1 配置分类](#161-配置分类)
    - [16.2 Azure Key Vault 集成](#162-azure-key-vault-集成)
    - [16.3 配置刷新机制](#163-配置刷新机制)
17. [分布式追踪方案](#17-分布式追踪方案)
    - [17.1 OpenTelemetry 集成](#171-opentelemetry-集成)
    - [17.2 追踪上下文传播](#172-追踪上下文传播)
    - [17.3 自定义追踪事件](#173-自定义追踪事件)
    - [17.4 追踪采样策略](#174-追踪采样策略)
18. [消息队列集成方案](#18-消息队列集成方案)
    - [18.1 队列选型](#181-队列选型)
    - [18.2 审计日志队列实现](#182-审计日志队列实现)
    - [18.3 死信队列配置](#183-死信队列配置)
    - [18.4 重试策略](#184-重试策略)
19. [缓存失效策略完善](#19-缓存失效策略完善)
    - [19.1 缓存分层架构](#191-缓存分层架构)
    - [19.2 L1 + L2 缓存实现](#192-l1--l2-缓存实现)
    - [19.3 Bloom Filter 防缓存穿透](#193-bloom-filter-防缓存穿透)
    - [19.4 主动失效策略](#194-主动失效策略)
20. [数据库迁移策略](#20-数据库迁移策略)
    - [20.1 迁移工具选型](#201-迁移工具选型)
    - [20.2 迁移目录结构](#202-迁移目录结构)
    - [20.3 迁移执行器](#203-迁移执行器)
    - [20.4 回滚策略](#204-回滚策略)
    - [20.5 零停机迁移](#205-零停机迁移)
21. [并发控制方案](#21-并发控制方案)
    - [21.1 乐观锁实现](#211-乐观锁实现)
    - [21.2 分布式锁（Redis RedLock）](#212-分布式锁redis-redlock)
    - [21.3 使用场景规范](#213-使用场景规范)
22. [IP 级别全局限流](#22-ip-级别全局限流)
    - [22.1 Nginx 层限流配置](#221-nginx-层限流配置)
    - [22.2 API Gateway 层限流](#222-api-gateway-层限流)
    - [22.3 应用层限流（双重防护）](#223-应用层限流双重防护)
23. [GraphQL 与 WebSocket 适配](#23-graphql-与-websocket-适配)
    - [23.1 GraphQL 管道适配](#231-graphql-管道适配)
    - [23.2 WebSocket 管道适配](#232-websocket-管道适配)
24. [多租户隔离方案](#24-多租户隔离方案)
    - [24.1 隔离级别](#241-隔离级别)
    - [24.2 行级隔离实现](#242-行级隔离实现)
    - [24.3 Schema 隔离实现](#243-schema-隔离实现)
25. [SDK 与客户端生成策略](#25-sdk-与客户端生成策略)
    - [25.1 OpenAPI 规范生成](#251-openapi-规范生成)
    - [25.2 客户端 SDK 生成](#252-客户端-sdk-生成)
26. [性能基准测试](#26-性能基准测试)
    - [26.1 基准测试场景](#261-基准测试场景)
    - [26.2 k6 测试脚本](#262-k6-测试脚本)
    - [26.3 性能回归检测](#263-性能回归检测)
27. [优化优先级路线图](#27-优化优先级路线图更新)

---

---

## 0. 核心领域模型与基础规范

> 【v3.3 新增】本章为原文档缺失的核心基础，开发必须先对齐本章内容再动工。

### 0.1 核心领域实体定义

#### 0.1.1 聚合根与实体总览

```
Insight 业务中枢核心领域模型

┌────────────────────────────────────────────────────┐
│  License（授权聚合根）                               │
│  ├─ Id: Guid                                       │
│  ├─ LicenseKey: string (加密存储)                  │
│  ├─ ActivatedAt: DateTime                          │
│  ├─ ExpiresAt: DateTime                            │
│  ├─ IsInGracePeriod: bool                          │
│  ├─ GracePeriodEndsAt: DateTime?                   │
│  ├─ BoundHardwareFingerprintId: Guid               │
│  └─ Status: LicenseStatus (Active/Expired/Revoked) │
└────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────┐
│  HardwareProfile（硬件档案聚合根）                   │
│  ├─ Id: Guid                                       │
│  ├─ Fingerprint: string (SHA256)                   │
│  ├─ CpuId: string                                  │
│  ├─ MotherboardId: string                          │
│  ├─ MacAddress: string                             │
│  ├─ RegisteredAt: DateTime                         │
│  ├─ Status: HardwareStatus (Active/Superseded)     │
│  └─ SupersededBy: Guid?                            │
└────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────┐
│  SystemLock（系统锁定聚合根）                         │
│  ├─ Id: Guid                                       │
│  ├─ Reason: string                                 │
│  ├─ LockedBy: string (UserId)                      │
│  ├─ LockedAt: DateTime                             │
│  ├─ UnlockedAt: DateTime?                          │
│  ├─ UnlockedBy: string?                            │
│  └─ SecurityLevel: SecurityLevel                   │
└────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────┐
│  AuditLog（审计日志，仅追加，不可修改删除）            │
│  ├─ Id: Guid                                       │
│  ├─ TraceId: string                                │
│  ├─ SpanId: string?                                │
│  ├─ Action: string                                 │
│  ├─ UserId: string?                                │
│  ├─ TenantId: Guid?                                │
│  ├─ IpAddress: string?                             │
│  ├─ DurationMs: int                                │
│  ├─ IsSuccess: bool                                │
│  ├─ ErrorCode: string?                             │
│  ├─ Hash: string (SHA256 哈希链)                   │
│  ├─ PreviousHash: string                           │
│  ├─ Signature: string (RSA 数字签名 Base64)        │
│  └─ CreatedAt: DateTime                            │
└────────────────────────────────────────────────────┘
```

#### 0.1.2 安全等级枚举与状态机

```csharp
public enum SecurityLevel
{
    Normal    = 0,   // 正常运行
    Elevated  = 1,   // 次要硬件变更 / 授权即将过期
    Degraded  = 2,   // 宽限期内（功能受限）
    Locked    = 3,   // 系统锁定（仅允许 IRecoveryCommand）
    Recovery  = 4,   // 恢复模式（验证 AdminKey 后进入）
    Emergency = 5    // 紧急模式（所有写操作禁止）
}
```

---

### 0.2 数据库 Schema（初始迁移）

以下为系统启动必须存在的初始 Schema，对应 EF Core Migration 文件 `20260101000000_InitialSchema`。

```sql
-- ============================================================
-- Insight 业务中枢 初始 Schema v1.0
-- ============================================================

-- 硬件档案表
CREATE TABLE HardwareProfiles (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    Fingerprint     NVARCHAR(64)     NOT NULL,
    CpuId           NVARCHAR(128)    NOT NULL,
    MotherboardId   NVARCHAR(128)    NOT NULL,
    MacAddress      NVARCHAR(64)     NOT NULL,
    RegisteredAt    DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    Status          TINYINT          NOT NULL DEFAULT 1, -- 1=Active, 2=Superseded
    SupersededBy    UNIQUEIDENTIFIER NULL,
    CONSTRAINT FK_HardwareProfiles_SupersededBy FOREIGN KEY (SupersededBy)
        REFERENCES HardwareProfiles(Id)
);
CREATE UNIQUE INDEX IX_HardwareProfiles_Fingerprint
    ON HardwareProfiles(Fingerprint) WHERE Status = 1;

-- 授权表
CREATE TABLE Licenses (
    Id                         UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    LicenseKey                 NVARCHAR(512)    NOT NULL,
    ActivatedAt                DATETIME2(7)     NOT NULL,
    ExpiresAt                  DATETIME2(7)     NOT NULL,
    GracePeriodEndsAt          DATETIME2(7)     NULL,
    BoundHardwareFingerprintId UNIQUEIDENTIFIER NOT NULL,
    Status                     TINYINT          NOT NULL DEFAULT 1, -- 1=Active, 2=Expired, 3=Revoked
    CreatedAt                  DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Licenses_HardwareProfile FOREIGN KEY (BoundHardwareFingerprintId)
        REFERENCES HardwareProfiles(Id)
);
CREATE INDEX IX_Licenses_ExpiresAt ON Licenses(ExpiresAt) WHERE Status = 1;

-- 系统锁定记录表
CREATE TABLE SystemLocks (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    Reason          NVARCHAR(500)    NOT NULL,
    LockedBy        NVARCHAR(128)    NOT NULL,
    LockedAt        DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    UnlockedAt      DATETIME2(7)     NULL,
    UnlockedBy      NVARCHAR(128)    NULL,
    SecurityLevel   TINYINT          NOT NULL
);
CREATE INDEX IX_SystemLocks_LockedAt ON SystemLocks(LockedAt DESC);

-- 审计日志表（仅追加，禁止 UPDATE/DELETE）
CREATE TABLE SecurityAuditLogs (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    TraceId         NVARCHAR(128)    NOT NULL,
    SpanId          NVARCHAR(64)     NULL,
    Action          NVARCHAR(256)    NOT NULL,
    UserId          NVARCHAR(128)    NULL,
    TenantId        UNIQUEIDENTIFIER NULL,
    IpAddress       NVARCHAR(64)     NULL,
    DurationMs      INT              NOT NULL DEFAULT 0,
    IsSuccess       BIT              NOT NULL,
    ErrorCode       NVARCHAR(128)    NULL,
    Hash            NVARCHAR(64)     NOT NULL,
    PreviousHash    NVARCHAR(64)     NOT NULL,
    Signature       NVARCHAR(512)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME()
);
DENY UPDATE ON SecurityAuditLogs TO AppUser;
DENY DELETE ON SecurityAuditLogs TO AppUser;
CREATE INDEX IX_AuditLogs_CreatedAt ON SecurityAuditLogs(CreatedAt DESC);
CREATE INDEX IX_AuditLogs_UserId    ON SecurityAuditLogs(UserId, CreatedAt DESC);
CREATE INDEX IX_AuditLogs_Action    ON SecurityAuditLogs(Action, CreatedAt DESC);

-- 审计日志归档表
CREATE TABLE SecurityAuditLogsArchive (
    Id              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    TraceId         NVARCHAR(128)    NOT NULL,
    SpanId          NVARCHAR(64)     NULL,
    Action          NVARCHAR(256)    NOT NULL,
    UserId          NVARCHAR(128)    NULL,
    TenantId        UNIQUEIDENTIFIER NULL,
    IpAddress       NVARCHAR(64)     NULL,
    DurationMs      INT              NOT NULL,
    IsSuccess       BIT              NOT NULL,
    ErrorCode       NVARCHAR(128)    NULL,
    Hash            NVARCHAR(64)     NOT NULL,
    PreviousHash    NVARCHAR(64)     NOT NULL,
    Signature       NVARCHAR(512)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL,
    ArchivedAt      DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- 审计日志 Outbox 表（防进程崩溃丢失审计）
CREATE TABLE AuditLogOutbox (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    Payload         NVARCHAR(MAX)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    ProcessedAt     DATETIME2(7)     NULL,
    RetryCount      INT              NOT NULL DEFAULT 0,
    Error           NVARCHAR(1000)   NULL
);
CREATE INDEX IX_AuditOutbox_Unprocessed
    ON AuditLogOutbox(CreatedAt) WHERE ProcessedAt IS NULL;

-- AdminKey 表（RecoverSystemCommand 校验依据）
CREATE TABLE AdminKeys (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    KeyHash         NVARCHAR(128)    NOT NULL,  -- PBKDF2 哈希，不存明文
    Salt            NVARCHAR(64)     NOT NULL,
    CreatedBy       NVARCHAR(128)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAt       DATETIME2(7)     NOT NULL,
    IsRevoked       BIT              NOT NULL DEFAULT 0,
    RevokedAt       DATETIME2(7)     NULL,
    RevokedBy       NVARCHAR(128)    NULL
);
CREATE INDEX IX_AdminKeys_Active ON AdminKeys(ExpiresAt) WHERE IsRevoked = 0;

-- 恢复令牌表
CREATE TABLE RecoveryTokens (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    Token           NVARCHAR(128)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAt       DATETIME2(7)     NOT NULL,
    ConsumedAt      DATETIME2(7)     NULL,
    ConsumedBy      NVARCHAR(128)    NULL
);
CREATE INDEX IX_RecoveryTokens_Token_ConsumedAt
    ON RecoveryTokens(Token, ConsumedAt, ExpiresAt);

-- 幂等性记录表
CREATE TABLE IdempotencyRecords (
    RequestKey      NVARCHAR(256)    NOT NULL PRIMARY KEY,
    ResponseJson    NVARCHAR(MAX)    NOT NULL,
    CreatedAt       DATETIME2(7)     NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAt       DATETIME2(7)     NOT NULL
);
CREATE INDEX IX_Idempotency_ExpiresAt ON IdempotencyRecords(ExpiresAt);
```

---

### 0.3 统一错误码与 HTTP 响应体格式

所有 API 响应必须遵循统一格式，前后端不得自行定义结构。

#### 0.3.1 HTTP 响应体格式

```json
// 成功响应
{
  "success": true,
  "data": {},
  "traceId": "00-abc123-def456-01",
  "timestamp": "2026-02-23T10:00:00Z"
}

// 失败响应
{
  "success": false,
  "error": {
    "code": "SYSTEM_LOCKED",
    "message": "当前系统处于锁定状态，写操作被拒绝",
    "details": []
  },
  "traceId": "00-abc123-def456-01",
  "timestamp": "2026-02-23T10:00:00Z"
}
```

#### 0.3.2 错误码枚举表

| HTTP 状态码 | 错误码 | 对应异常 | 说明 |
|-------------|--------|----------|------|
| 400 | `VALIDATION_FAILED` | `ValidationException` | 请求参数校验失败 |
| 401 | `UNAUTHORIZED` | `UnauthorizedException` | 缺少或无效凭据 |
| 403 | `FORBIDDEN` | `ForbiddenException` | 权限不足 |
| 404 | `NOT_FOUND` | `NotFoundException` | 资源不存在 |
| 409 | `CONFLICT` | `ConflictException` | 资源冲突 |
| 422 | `SYSTEM_LOCKED` | `SystemLockedException` | 系统锁定状态下禁止写操作 |
| 422 | `HARDWARE_MISMATCH` | `HardwareMismatchException` | 硬件指纹不匹配 |
| 422 | `LICENSE_EXPIRED` | `LicenseExpiredException` | 授权已过期且超出宽限期 |
| 429 | `RATE_LIMIT_EXCEEDED` | `TooManyRequestsException` | 请求超过频率限制 |
| 500 | `INTERNAL_ERROR` | `Exception`（未处理）| 内部错误（不暴露详情）|
| 503 | `SERVICE_UNAVAILABLE` | `CircuitOpenException` | 依赖服务熔断 |

#### 0.3.3 全局异常中间件实现

```csharp
public class GlobalExceptionMiddleware
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try { await _next(ctx); }
        catch (Exception ex) { await HandleExceptionAsync(ctx, ex); }
    }

    private async Task HandleExceptionAsync(HttpContext ctx, Exception ex)
    {
        var traceId = Activity.Current?.Id ?? ctx.TraceIdentifier;

        var (statusCode, errorCode, message) = ex switch
        {
            ValidationException     => (400, "VALIDATION_FAILED",   "请求参数校验失败"),
            UnauthorizedException   => (401, "UNAUTHORIZED",         ex.Message),
            ForbiddenException      => (403, "FORBIDDEN",            ex.Message),
            NotFoundException       => (404, "NOT_FOUND",            ex.Message),
            ConflictException       => (409, "CONFLICT",             ex.Message),
            SystemLockedException   => (422, "SYSTEM_LOCKED",        ex.Message),
            HardwareMismatchException => (422, "HARDWARE_MISMATCH",  ex.Message),
            LicenseExpiredException => (422, "LICENSE_EXPIRED",      ex.Message),
            TooManyRequestsException => (429, "RATE_LIMIT_EXCEEDED", ex.Message),
            _                       => (500, "INTERNAL_ERROR",       "服务器内部错误")
        };

        if (statusCode == 500)
            _logger.LogError(ex, "未处理异常 TraceId={TraceId}", traceId);
        else
            _logger.LogWarning("业务异常 {Code} TraceId={TraceId}", errorCode, traceId);

        ctx.Response.StatusCode = statusCode;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new
        {
            success = false,
            error = new { code = errorCode, message,
                details = ex is ValidationException ve
                    ? ve.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
                    : null },
            traceId,
            timestamp = DateTime.UtcNow
        });
    }
}
```

---

### 0.4 RecoverSystemCommand AdminKey 校验逻辑【v3.3 新增】

> 原文档中 `RecoverSystemCommand` 携带 `AdminKey` 参数但未定义验证逻辑，这是最大的安全漏洞。本节补充完整校验实现。

#### 0.4.1 失败计数器接口（跨实例 Redis 计数）【v3.4 新增】

> 【P1 修复】多实例场景下内存计数失效，必须使用 Redis 实现跨实例原子计数。

```csharp
// 失败计数器接口
public interface IFailureCounter
{
    // 原子递增计数，返回当前累计值
    Task<long> IncrementAsync(string key, CancellationToken ct = default);
    
    // 获取当前计数
    Task<long> GetAsync(string key, CancellationToken ct = default);
    
    // 重置计数
    Task ResetAsync(string key, CancellationToken ct = default);
}

// Redis 实现（基于 String + INCR 原子操作）
public class RedisFailureCounter : IFailureCounter
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly TimeSpan _expireAfter = TimeSpan.FromMinutes(30); // 30分钟无活动自动过期

    public RedisFailureCounter(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    public async Task<long> IncrementAsync(string key, CancellationToken ct = default)
    {
        var fullKey = $"failure_counter:{key}";
        var count = await _db.StringIncrementAsync(fullKey);
        
        // 首次递增时设置过期时间
        if (count == 1)
            await _db.KeyExpireAsync(fullKey, _expireAfter);
            
        return count;
    }

    public async Task<long> GetAsync(string key, CancellationToken ct = default)
    {
        var fullKey = $"failure_counter:{key}";
        var value = await _db.StringGetAsync(fullKey);
        return value.HasValue ? (long)value : 0;
    }

    public async Task ResetAsync(string key, CancellationToken ct = default)
    {
        var fullKey = $"failure_counter:{key}";
        await _db.KeyDeleteAsync(fullKey);
    }
}

// DI 注册
services.AddSingleton<IFailureCounter, RedisFailureCounter>();
```

#### 0.4.2 分布式锁接口【v3.5 修订】

> 【P1 修复】AuditOutboxWorker 多实例竞争防护需要 Redis RedLock。

```csharp
// 分布式锁接口
public interface IDistributedLock
{
    Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken ct = default);
}

public interface IDistributedLockHandle : IAsyncDisposable
{
    bool IsAcquired { get; }
}

// Redis RedLock 实现（简化版单节点）
public class RedisDistributedLock : IDistributedLock
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisDistributedLock(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    public async Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken ct = default)
    {
        var lockKey = $"lock:{resource}";
        var deadline = DateTime.UtcNow.Add(waitTime);

        while (DateTime.UtcNow < deadline)
        {
            var lockValue = Guid.NewGuid().ToString();
            var acquired = await _db.StringSetAsync(
                lockKey,
                lockValue,
                expiry,
                When.NotExists);

            if (acquired)
                return new LockHandle(_db, lockKey, lockValue, true);

            await Task.Delay(retryTime, ct);
        }

        return new LockHandle(_db, lockKey, null, false);
    }

    private class LockHandle : IDistributedLockHandle
    {
        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string? _value;
        public bool IsAcquired { get; }
        private bool _disposed;

        public LockHandle(IDatabase db, string key, string? value, bool isAcquired)
        {
            _db = db;
            _key = key;
            _value = value;
            IsAcquired = isAcquired;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;

            if (!IsAcquired || string.IsNullOrWhiteSpace(_value))
                return;

            var script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end
            ";

            await _db.ScriptEvaluateAsync(script, new RedisKey[] { _key }, new RedisValue[] { _value });
        }
    }
}

// DI 注册
services.AddSingleton<IDistributedLock, RedisDistributedLock>();
```

```csharp
// AdminKey 校验服务
public class AdminKeyService : IAdminKeyService
{
    private readonly AppDbContext _db;

    // 验证 AdminKey：使用 PBKDF2 与 DB 中存储的哈希比对，不存明文
    public async Task<bool> ValidateAsync(string plainAdminKey, CancellationToken ct)
    {
        // AdminKey 必须符合格式：至少32字符，包含大小写字母和数字
        if (string.IsNullOrWhiteSpace(plainAdminKey) || plainAdminKey.Length < 32)
            return false;

        var activeKeys = await _db.AdminKeys
            .Where(k => !k.IsRevoked && k.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var stored in activeKeys)
        {
            var saltBytes = Convert.FromBase64String(stored.Salt);
            var computedHashBytes =
                KeyDerivation.Pbkdf2(
                    password: plainAdminKey,
                    salt: saltBytes,
                    prf: KeyDerivationPrf.HMACSHA256,
                    iterationCount: 310000,  // OWASP 推荐值
                    numBytesRequested: 32
                );
            var storedHashBytes = Convert.FromBase64String(stored.KeyHash);

            if (CryptographicOperations.FixedTimeEquals(computedHashBytes, storedHashBytes))
                return true;
        }
        return false;
    }
}

// RecoverSystemCommand Handler（含 AdminKey 校验）
public class RecoverSystemCommandHandler : IRequestHandler<RecoverSystemCommand, bool>
{
    public async Task<bool> Handle(RecoverSystemCommand cmd, CancellationToken ct)
    {
        // 1. 验证恢复 Token（一次性令牌，防重放）
        if (!await _tokenRepo.ValidateAndConsumeAsync(cmd.Token, ct))
            throw new UnauthorizedException("无效或已使用的恢复令牌");

        // 2. 验证 AdminKey（PBKDF2 比对，常量时间，防时序攻击）
        if (!await _adminKeyService.ValidateAsync(cmd.AdminKey, ct))
        {
            // 记录失败尝试（达到阈值则触发 Emergency 级别）
            var failCount = await _failureCounter.IncrementAsync("admin_key_failure", ct);
            if (failCount >= 5)
                await _securityLevelService.UpgradeToAsync(SecurityLevel.Emergency);

            throw new ForbiddenException("AdminKey 验证失败");
        }

        // 3. 执行恢复操作
        await _securityLevelService.DowngradeToAsync(SecurityLevel.Recovery);
        await _lockRepo.CloseCurrentLockAsync(cmd.UserId, ct);

        return true;
    }
}
```

恢复令牌必须保证原子性消费，禁止“先校验再消费”的分离步骤。推荐在存储层使用单条语句完成校验与消费，例如：

```sql
UPDATE RecoveryTokens
SET ConsumedAt = SYSUTCDATETIME()
WHERE Token = @token
  AND ConsumedAt IS NULL
  AND ExpiresAt > SYSUTCDATETIME();
```

以受影响行数作为成功标志，分布式缓存实现需使用 Lua 脚本或等价原子操作完成校验与删除。

---

## 1. 现状评估

### 1.1 三层架构回顾

```
┌─────────────────────────────────────┐
│  表现层 (Presentation Layer)         │
│  Controllers · Views · Filters      │
├─────────────────────────────────────┤
│  业务逻辑层 (Business Logic Layer)   │
│  Services · Validators · Pipelines  │
├─────────────────────────────────────┤
│  数据访问层 (Data Access Layer)      │
│  Repositories · DbContext · Mappers │
└─────────────────────────────────────┘
```

### 1.2 当前架构的固有风险

在强管控业务场景下，MVC 三层架构如果缺乏规范约束，容易出现以下问题：

| 风险类型 | 典型表现 | 危害等级 |
|---|---|---|
| 职责下沉 | 业务逻辑渗漏到 Controller | 🔴 高 |
| 职责上浮 | Service 直接操作 DbContext | 🔴 高 |
| 横切污染 | 认证/日志逻辑散落各处 | 🟡 中 |
| 贫血 Service | Service 只是 Repository 的透传壳 | 🟡 中 |
| 数据层越权 | Repository 包含业务判断逻辑 | 🟡 中 |
| 循环依赖 | Service A 依赖 Service B 反向依赖 | 🔴 高 |

---

---

## 2. 总线控制机制（MediatR Pipeline）

### 2.1 总线是什么

在本系统中，**总线就是 MediatR**——一个进程内的中介者（Mediator）。所有请求不再由调用方直接持有 Service 引用并调用，而是统一发给 MediatR，由它负责找到对应的处理器并执行。

```csharp
// 传统方式：Controller 直接持有 Service，调用方知道谁来处理
await _licenseService.LockAsync(reason);

// 总线方式：Controller 只管发消息，调用方不知道谁来处理
await _mediator.Send(new LockSystemCommand { Reason = reason });
```

"调用方不知道谁来处理"正是总线设计的核心价值——**解耦**，以及由解耦带来的**集中管控能力**。

类比硬件总线（Bus）：CPU、内存、外设不直接互连，所有数据都走总线，总线上可以做仲裁、优先级和权限控制。MediatR 的管道（Pipeline）就是软件总线的"仲裁层"，每一个请求无论来自哪里，**必须经过同一套管道**。这就是"强管控"的实现机制。

---

### 2.2 三种消息类型

MediatR 支持三种消息语义，对应系统中不同的操作类型：

| 类型 | 接口 | 语义 | 典型场景 |
|---|---|---|---|
| 命令 / 查询 | `IRequest<TResponse>` | 有返回值，一对一处理 | 锁定系统、查询状态 |
| 事件 | `INotification` | 无返回值，一对多广播 | 安全等级变更通知 |
| 流式响应 | `IStreamRequest<T>` | 持续推送数据 | 实时日志推送（可选） |

```csharp
// ── 命令：写操作，有副作用 ──────────────────────────────────
public record LockSystemCommand(string Reason, string UserId)
    : IRequest<LockResult>, ITransactionalCommand;

public record RefreshLicenseCommand(string Token)
    : IRequest<bool>;

public record RecoverSystemCommand(string Token, string OtpCode, string AdminKey)
    : IRequest<bool>, IRecoveryCommand;   // 标记接口：锁定状态下允许执行

// ── 查询：读操作，无副作用 ──────────────────────────────────
public record GetSystemStatusQuery()
    : IRequest<SystemStatusDto>, IReadOnlyRequest;

public record GetAuditLogsQuery(AuditLogQuerySpec Spec)
    : IRequest<PagedResult<AuditLog>>, IReadOnlyRequest;

// ── 事件：状态变更后广播，不关心谁处理 ──────────────────────
public record SecurityLevelChangedEvent(SecurityLevel From, SecurityLevel To)
    : INotification;

public record HardwareChangeDetectedEvent(ChangeReport Report)
    : INotification;

public record SystemLockedEvent(Guid LockRecordId, string Reason)
    : INotification;
```

---

### 2.3 管道全链路

所有请求经过 8 层管道行为，任意一层拒绝则请求终止，后续层不执行：

```
所有请求（命令 / 查询）
    │
    ▼
[1] AuthenticationBehavior   ← 无令牌 / 令牌无效 → 401，终止
    │
    ▼
[2] AuthorizationBehavior    ← 无对应权限 → 403，终止
    │
    ▼
[3] RateLimitBehavior        ← 超过频率上限 → 429，终止
    │
    ▼
[4] HardwareGuardBehavior    ← 系统锁定且为写操作 → 熔断，终止
    │
    ▼
[5] DataValidationBehavior   ← 入参校验失败 → 400，终止
    │
    ▼
[6] AuditBehavior            ← 记录操作（异步，成功/失败均记录）
    │
    ▼
[7] IdempotencyBehavior      ← 请求去重（仅写命令）
    │
    ▼
[8] TransactionBehavior      ← 开启数据库事务（仅写命令）
    │
    ▼
Handler（真正的业务逻辑，到达此处说明所有管控已通过）
```

**顺序设计原则**：越早失败越好，越重的操作越靠后。认证失败不应触发限流计数；审计写入发生在事务完成之后，Outbox 使用独立事务记录最终结果；事务尽量包裹最少的代码。

---

### 2.4 管道行为完整实现

每个 Behavior 的骨架相同——包裹 `next()`，在前后插入控制逻辑：

```csharp
public class XxxBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,  // 指向下一层
        CancellationToken ct)
    {
        // 前置控制逻辑

        var response = await next();  // 调用下一层（最终到达 Handler）

        // 后置处理逻辑

        return response;
    }
}
```

#### 第 1 层：认证（AuthenticationBehavior）

```csharp
public class AuthenticationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        // 匿名请求（健康检查等）直接放行
        if (request is IAnonymousRequest)
            return await next();

        var authHeader = _http.HttpContext?.Request.Headers["Authorization"].ToString();
        var apiKey     = _http.HttpContext?.Request.Headers["X-Api-Key"].ToString();

        ClaimsPrincipal? principal = null;

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            principal = _token.ValidateJwt(authHeader[7..]);
        else if (!string.IsNullOrEmpty(apiKey))
            principal = _token.ValidateApiKey(apiKey);

        if (principal is null)
            throw new UnauthorizedException("缺少有效的认证凭据");

        // 将身份注入 HttpContext，后续层直接读取
        _http.HttpContext!.User = principal;

        return await next();
    }
}
```

#### 第 2 层：授权（AuthorizationBehavior）

```csharp
public class AuthorizationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        // 从请求类型上读取所需权限（Attribute 标注，无需每个 Handler 手动判断）
        var required = typeof(TRequest)
            .GetCustomAttributes<RequirePermissionAttribute>()
            .Select(a => a.Permission)
            .ToArray();

        if (required.Length == 0)
            return await next();

        var user = _http.HttpContext!.User;

        foreach (var permission in required)
        {
            if (!await _authService.HasPermissionAsync(user, permission))
                throw new ForbiddenException($"缺少权限: {permission}");
        }

        return await next();
    }
}

// 用法：在命令类上标注所需权限，授权逻辑与业务逻辑完全解耦
[RequirePermission("system.lock")]
public record LockSystemCommand(string Reason, string UserId)
    : IRequest<LockResult>, ITransactionalCommand;
```

#### 第 3 层：限流（RateLimitBehavior）

```csharp
public class RateLimitBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var userId = _http.HttpContext!.User.GetUserId();
        var action = typeof(TRequest).Name;
        var key    = $"rl:{userId}:{action}";          // 按用户 + 操作类型组合，粒度精确
        var policy = GetPolicyFor(request);

        var count  = await _cache.IncrementAsync(key, TimeSpan.FromSeconds(policy.WindowSeconds));

        if (count > policy.PermitLimit)
        {
            _http.HttpContext.Response.Headers["Retry-After"] =
                policy.WindowSeconds.ToString();
            throw new TooManyRequestsException(
                $"操作 {action} 超过频率限制 {policy.PermitLimit}/{policy.WindowSeconds}s");
        }

        return await next();
    }

    // 不同请求类型使用不同限流策略
    private RateLimitPolicy GetPolicyFor(TRequest request) => request switch
    {
        IAdminCommand => _options.AdminLimit,
        IWriteCommand => _options.WriteLimit,
        _             => _options.DefaultLimit
    };
}
```

限流计数的 `IncrementAsync` 必须是原子操作。单实例部署可使用 L1（MemoryCache）实现，**多实例部署必须使用 Redis 或等价的分布式原子计数器作为权威计数来源**，L1 仅可作为短 TTL 的本地读缓存或直接禁用，以确保与第 22 章的 IP 限流实现一致。

#### 第 4 层：硬件守卫（HardwareGuardBehavior）

```csharp
public class HardwareGuardBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var level = await _securityLevelService.GetCurrentLevelAsync();

        // 读操作：除紧急模式外均放行
        if (request is IReadOnlyRequest && level < SecurityLevel.Emergency)
            return await next();

        // 写操作：按安全等级决定是否拦截
        var blocked = level switch
        {
            SecurityLevel.Locked    => request is not IRecoveryCommand,
            SecurityLevel.Recovery  => request is not IRecoveryCommand,
            SecurityLevel.Emergency => true,
            _                       => false
        };

        if (blocked)
            throw new SystemLockedException(
                $"当前安全等级 [{level}] 禁止执行写操作: {typeof(TRequest).Name}");

        return await next();
    }
}

// 标记接口：恢复命令可以在锁定状态下执行
public interface IRecoveryCommand { }

public record RecoverSystemCommand(string Token, string OtpCode, string AdminKey)
    : IRequest<bool>, IRecoveryCommand;
```

#### 第 5 层：数据验证（DataValidationBehavior）

```csharp
public class DataValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!_validators.Any())
            return await next();

        // 并行执行所有验证器，聚合全部错误一次性返回
        var results  = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(request, ct)));

        var failures = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Any())
            throw new ValidationException(failures);

        return await next();
    }
}

// 对应的 FluentValidation 验证器，与 Handler 分离，单独注册
public class LockSystemCommandValidator : AbstractValidator<LockSystemCommand>
{
    public LockSystemCommandValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("锁定原因不能为空")
            .MaximumLength(500).WithMessage("锁定原因不超过 500 字符");

        RuleFor(x => x.UserId)
            .NotEmpty();
    }
}
```

#### 第 6 层：审计（AuditBehavior）

```csharp
public class AuditBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IBackgroundJobQueue _queue;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var sw        = Stopwatch.StartNew();
        var requestId = Activity.Current?.Id ?? Guid.NewGuid().ToString();
        var userId    = _http.HttpContext?.User.GetUserId();
        var ip        = _http.HttpContext?.Connection.RemoteIpAddress?.ToString();

        Exception? error = null;
        TResponse  response;

        try
        {
            response = await next();
        }
        catch (Exception ex)
        {
            error = ex;
            throw;   // 审计层不吞异常，继续向上抛
        }
        finally
        {
            sw.Stop();
            var traceId = Activity.Current?.Id ?? requestId;
            var spanId  = Activity.Current?.SpanId.ToString();

            // 【v3.3 修订】使用 Outbox 模式写入审计日志，防止进程崩溃导致审计记录永久丢失。
            // 原设计仅入内存队列，进程崩溃时队列内容丢失，金融级系统不可接受。
            // Outbox 先同步写入数据库（独立事务，不参与主业务事务），
            // 由后台 Worker 异步处理并写入最终目标（如哈希链签名审计表）。
            var entry = new AuditEntry
            {
                RequestId  = requestId,
                TraceId    = traceId,
                SpanId     = spanId,
                Action     = typeof(TRequest).Name,
                UserId     = userId,
                IpAddress  = ip,
                DurationMs = (int)sw.ElapsedMilliseconds,
                IsSuccess  = error is null,
                ErrorCode  = error?.GetType().Name,
                CreatedAt  = DateTime.UtcNow
            };

            // Outbox 写入（独立事务，主业务回滚不影响审计保留）
            try
            {
                await _outboxWriter.WriteAsync(entry, CancellationToken.None);
            }
            catch (Exception outboxEx)
            {
                // Outbox 写入失败时降级到结构化日志（不抛出，避免影响主请求）
                _logger.LogError(outboxEx,
                    "审计 Outbox 写入失败，降级到结构化日志 Action={Action} TraceId={TraceId}",
                    entry.Action, entry.TraceId);
            }
        }

        return response;
    }
}
```

#### Outbox 写入约定

Outbox 与业务事务边界说明：本方案不与主业务事务共享。Outbox 写入发生在 TransactionBehavior 完成之后，记录以请求最终执行结果为准；为降低独立事务的窗口风险，必须提供重试、告警与对账补录能力。

Outbox 写入必须满足以下约束：
- 使用独立的 DbConnection 或 IDbContextFactory<AppDbContext> 创建上下文
- 不参与外部事务作用域
- 写入失败不得影响主业务请求的正常返回
- 写入失败需记录指标并触发告警，支持离线对账补齐

```csharp
public interface IOutboxWriter
{
    Task WriteAsync(AuditEntry entry, CancellationToken ct);
}
```

#### 第 7 层：幂等性（IdempotencyBehavior）

```csharp
public interface IIdempotentRequest
{
    string RequestId { get; }
}

public class IdempotencyBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IDistributedCache _cache;
    private readonly IDistributedLock _lock;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not IIdempotentRequest idempotentRequest)
            return await next();

        var key = $"idempotency:{typeof(TRequest).Name}:{idempotentRequest.RequestId}";
        var cached = await _cache.GetAsync<TResponse>(key, ct);
        if (cached is not null)
            return cached;

        await using var handle = await _lock.AcquireAsync(key, TimeSpan.FromSeconds(30), ct);

        cached = await _cache.GetAsync<TResponse>(key, ct);
        if (cached is not null)
            return cached;

        var response = await next();
        await _cache.SetAsync(key, response, TimeSpan.FromHours(24), ct);
        return response;
    }
}

public record CreateOrderCommand(string RequestId, int UserId)
    : IRequest<CreateOrderResult>, IIdempotentRequest;
```

#### 第 8 层：事务（TransactionBehavior）

```csharp
// 仅对实现了 ITransactionalCommand 标记接口的命令生效
public class TransactionBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalCommand
{
    private readonly IUnitOfWork _uow;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        await using var tx = await _uow.BeginTransactionAsync(ct);
        try
        {
            var response = await next();  // Handler 在事务内执行
            await tx.CommitAsync(ct);
            return response;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}

// 标记接口：需要事务保护的命令实现此接口
public interface ITransactionalCommand { }

public record LockSystemCommand(string Reason, string UserId)
    : IRequest<LockResult>, ITransactionalCommand;   // 涉及多表写入，需要事务

public record GetSystemStatusQuery()
    : IRequest<SystemStatusDto>, IReadOnlyRequest;   // 查询不需要事务
```

---

### 2.5 事件总线：状态变更广播

命令执行成功后，通过 `INotification` 向多个订阅者广播事件，下游响应与主流程完全解耦：

```csharp
// Handler 发布事件，不需要知道谁来处理
public class LockSystemCommandHandler : IRequestHandler<LockSystemCommand, LockResult>
{
    public async Task<LockResult> Handle(LockSystemCommand cmd, CancellationToken ct)
    {
        var record = await _lockRepo.CreateAsync(new LockRecord { Reason = cmd.Reason });
        await _securityLevelService.UpgradeToAsync(SecurityLevel.Locked);

        // 广播事件，订阅者自行响应
        await _mediator.Publish(new SystemLockedEvent(record.Id, cmd.Reason), ct);

        return new LockResult(record.Id);
    }
}

// 订阅者 1：发送告警通知
public class SendLockAlertHandler : INotificationHandler<SystemLockedEvent>
{
    public async Task Handle(SystemLockedEvent evt, CancellationToken ct)
        => await _alertService.SendCriticalAsync($"系统已锁定: {evt.Reason}");
}

// 订阅者 2：主动失效相关缓存
public class InvalidateCacheOnLockHandler : INotificationHandler<SystemLockedEvent>
{
    public async Task Handle(SystemLockedEvent evt, CancellationToken ct)
    {
        _cache.Remove("license:status");
        _cache.Remove("security:level");
    }
}

// 订阅者 3：更新健康检查状态
public class UpdateHealthOnLockHandler : INotificationHandler<SystemLockedEvent>
{
    public async Task Handle(SystemLockedEvent evt, CancellationToken ct)
        => await _healthTracker.ReportDegradedAsync("system.lock", evt.Reason);
}
```

---

### 2.6 注册顺序决定执行顺序

```csharp
// Program.cs
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);

    // 注册顺序 = 执行顺序（先注册先执行）
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));  // 1
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));   // 2
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));       // 3
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));   // 4
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));  // 5
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));           // 6
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));     // 7
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));     // 8
});
```

---

### 2.7 总线设计的核心收益

| 对比维度 | 无总线（传统方式） | 有总线（MediatR 管道） |
|---|---|---|
| 认证检查 | 每个 Controller 手动加 `[Authorize]` | 统一在管道第 1 层，无遗漏风险 |
| 权限判断 | 散落在各 Service 方法头部 | 统一在管道第 2 层，声明式标注 |
| 限流逻辑 | 需要在每个端点单独处理 | 统一在管道第 3 层，策略集中配置 |
| 审计日志 | 开发者手动在每个方法末尾写日志 | 统一在管道第 6 层，不可绕过 |
| 幂等性保护 | 需要在每个写操作实现去重 | 统一在管道第 7 层，避免重复处理 |
| 事务管理 | `_db.Database.BeginTransaction()` 散落各处 | 统一在管道第 8 层，标记接口控制范围 |
| 新增管控规则 | 需要逐一修改所有 Service | 新增一个 Behavior 注册即可，零侵入 |

Handler（业务逻辑）编写时可以完全假设：**"能到达我这里的请求，认证、权限、限流、硬件状态、数据格式都已经没问题了。"** 这就是强管控总线的核心收益。

---

### 2.8 组件热插拔设计

在强管控业务系统中，组件热插拔用于实现：
- 安全策略的动态调整（如临时开启/关闭某种检查）
- 模块化的功能扩展（如插件式审计、日志、降级策略）
- 运行时的容灾切换（如主备授权服务切换）

> 【v3.3 修订】原设计中 `DynamicPipelineManager` 使用了不存在的 `IMutableServiceProvider` 接口，.NET 标准 DI 容器不支持运行时修改注册，该代码无法编译。修订为 **Feature Flag + 条件跳过** 模式。

#### 2.8.1 Feature Flag 驱动的动态管道行为

所有 Behavior 在启动时已注册到 DI 容器（这是不变的）。"热插拔"通过在 Behavior 内部读取 Feature Flag 来决定是否跳过。

```csharp
// Feature Flag 服务接口
public interface IFeatureFlag
{
    bool IsEnabled(string key);
    Task SetAsync(string key, bool enabled);
}

// 基于 Redis 的 Feature Flag 实现（支持跨实例同步）
public class RedisFeatureFlag : IFeatureFlag
{
    private readonly IDistributedCache _cache;

    public bool IsEnabled(string key)
    {
        var val = _cache.GetString($"ff:{key}");
        return val is null ? true : val == "1"; // 默认开启
    }

    public async Task SetAsync(string key, bool enabled)
    {
        await _cache.SetStringAsync($"ff:{key}", enabled ? "1" : "0",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(365)
            });
    }
}

// Feature Flag 键名常量
public static class FeatureFlags
{
    public const string HardwareGuard    = "hardware_guard";
    public const string RateLimiting     = "rate_limiting";
    public const string DetailedAudit    = "detailed_audit";
    public const string StrictValidation = "strict_validation";
    public const string IdempotencyCheck = "idempotency_check";
}
```

#### 2.8.2 带条件跳过的通用 Behavior 包装器

```csharp
public class ConditionalBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IPipelineBehavior<TRequest, TResponse> _inner;
    private readonly IFeatureFlag _featureFlag;
    private readonly string _flagKey;

    public ConditionalBehavior(
        IPipelineBehavior<TRequest, TResponse> inner,
        IFeatureFlag featureFlag,
        string flagKey)
    {
        _inner = inner;
        _featureFlag = featureFlag;
        _flagKey = flagKey;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!_featureFlag.IsEnabled(_flagKey))
            return await next();

        return await _inner.Handle(request, next, ct);
    }
}
```

#### 2.8.3 特性开关管理 API

```csharp
[ApiController]
[Route("api/v1/feature-flags")]
[RequirePermission("system.admin")]
public class FeatureFlagController : ControllerBase
{
    [HttpGet]
    public Dictionary<string, bool> GetAll() => new()
    {
        [FeatureFlags.HardwareGuard]    = _ff.IsEnabled(FeatureFlags.HardwareGuard),
        [FeatureFlags.RateLimiting]     = _ff.IsEnabled(FeatureFlags.RateLimiting),
        [FeatureFlags.DetailedAudit]    = _ff.IsEnabled(FeatureFlags.DetailedAudit),
        [FeatureFlags.StrictValidation] = _ff.IsEnabled(FeatureFlags.StrictValidation),
    };

    [HttpPut("{key}")]
    public async Task<IActionResult> Set(string key, [FromBody] bool enabled)
    {
        var validKeys = new HashSet<string>
        {
            FeatureFlags.HardwareGuard, FeatureFlags.RateLimiting,
            FeatureFlags.DetailedAudit, FeatureFlags.StrictValidation
        };
        if (!validKeys.Contains(key)) return BadRequest("无效的 Feature Flag 键名");
        await _ff.SetAsync(key, enabled);
        await _mediator.Publish(new FeatureFlagChangedEvent(key, enabled, User.GetUserId()));
        return Ok();
    }
}
```

模块能力识别与前端协作边界：

- 能力识别：通过模块元数据（ModuleId/ModuleName/Dependencies）与当前激活的 Behavior 清单确定“当前具备的功能集合”，未加载模块或开关关闭即视为能力不可用。
- 前端协作：前端不承担安全或权限判定，仅提供可选输入（如 RequestId、设备指纹、客户端能力标识），最终是否生效由总线行为与特性开关决定。
- 无能力时处理：能力缺失时直接跳过对应 Behavior，并由降级策略接管（如绕过非关键校验、转为只读、使用本地缓存兜底），保证核心链路可用。

---

## 3. 职责边界划分

### 3.1 表现层（Controller）职责边界

#### ✅ Controller 应该做的

```csharp
[HttpPost("lock")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> LockSystem([FromBody] LockSystemRequest request)
{
    // ✅ 1. 入参映射（DTO → Service 入参）
    // ✅ 2. 调用 Service
    // ✅ 3. 出参映射（Service 结果 → HTTP 响应）
    // ✅ 4. 返回合适的 HTTP 状态码

    var result = await _systemService.LockSystemAsync(request.Reason, HttpContext.GetUserId());

    return result.IsSuccess
        ? Ok(ApiResponse.Success(result.Data))
        : StatusCode(result.HttpCode, ApiResponse.Fail(result.Error));
}
```

#### ❌ Controller 不应该做的

```csharp
// ❌ 错误示例：Controller 包含业务判断
[HttpPost("lock")]
public async Task<IActionResult> LockSystem([FromBody] LockSystemRequest request)
{
    // ❌ 业务规则不属于 Controller
    if (_hardwareService.GetStatus() != HardwareStatus.Normal)
        return BadRequest("硬件异常时不允许手动锁定");

    // ❌ 直接操作数据库不属于 Controller
    var record = new LockRecord { Reason = request.Reason, CreatedAt = DateTime.UtcNow };
    await _dbContext.LockRecords.AddAsync(record);
    await _dbContext.SaveChangesAsync();

    return Ok();
}
```

#### 优化建议：Controller 瘦身规范

```
Controller 方法行数上限：20 行
Controller 允许依赖：IXxxService（仅业务逻辑层接口）
Controller 禁止依赖：DbContext、Repository、硬件/授权底层服务
```

---

### 3.2 业务逻辑层（Service）职责边界

Service 是三层架构的核心，也是最容易膨胀和越权的层。需要明确区分两类 Service：

#### 分类设计

```
BLL/
├── ApplicationServices/        # 应用编排服务（组合多个领域服务）
│   ├── SystemManageService     # 系统管理（锁定、恢复、状态查询）
│   ├── LicenseApplicationService
│   └── AuditApplicationService
│
└── DomainServices/             # 单一职责的核心业务服务
    ├── HardwareSecurityService # 纯硬件逻辑
    ├── LicenseService          # 纯授权逻辑
    ├── IntegrityCheckService   # 纯完整性逻辑
    └── SecurityLevelService    # 纯安全等级状态机
```

#### 职责边界规则

| 服务类型 | 允许依赖 | 禁止依赖 | 典型职责 |
|---|---|---|---|
| ApplicationService | DomainService、Repository 接口 | DbContext、具体 ORM 类 | 业务编排、事务边界 |
| DomainService | Repository 接口、其他 DomainService | DbContext、HttpContext | 核心业务规则计算 |
| Repository | DbContext | 任何 Service | 数据 CRUD |

#### 常见越权问题及修正

**问题 1：Service 直接使用 DbContext**

```csharp
// ❌ 错误：Service 越权直接操作 ORM
public class LicenseService
{
    private readonly AppDbContext _db; // ❌ 应依赖接口，不应依赖具体实现

    public async Task<bool> ValidateAsync()
    {
        var license = await _db.Licenses
            .Where(l => l.IsActive)
            .FirstOrDefaultAsync(); // ❌ 查询逻辑应封装在 Repository
        // ...
    }
}

// ✅ 正确：通过 Repository 接口隔离
public class LicenseService
{
    private readonly ILicenseRepository _licenseRepo; // ✅ 依赖抽象

    public async Task<bool> ValidateAsync()
    {
        var license = await _licenseRepo.GetActiveAsync(); // ✅ 查询逻辑在 DAL
        // ...
    }
}
```

**问题 2：ApplicationService 缺少事务边界**

```csharp
// ❌ 错误：多步写操作无事务保护，部分失败导致数据不一致
public async Task LockSystemAsync(string reason, string userId)
{
    await _lockRepo.CreateAsync(new LockRecord { Reason = reason });
    await _securityLevelService.UpgradeToAsync(SecurityLevel.Locked); // 若此处失败，锁定记录已创建
    await _auditRepo.LogAsync("SYSTEM_LOCKED", userId);               // 数据不一致
}

// ✅ 正确：ApplicationService 统一管理事务边界
public async Task LockSystemAsync(string reason, string userId)
{
    await using var tx = await _unitOfWork.BeginTransactionAsync();
    try
    {
        await _lockRepo.CreateAsync(new LockRecord { Reason = reason });
        await _securityLevelService.UpgradeToAsync(SecurityLevel.Locked);
        await _auditRepo.LogAsync("SYSTEM_LOCKED", userId);
        await tx.CommitAsync();
    }
    catch
    {
        await tx.RollbackAsync();
        throw;
    }
}
```

---

### 3.3 数据访问层（Repository）职责边界

#### Repository 的正确粒度

```csharp
// ✅ Repository 只负责数据操作，不包含业务判断
public interface ILicenseRepository
{
    Task<SystemLicense?> GetActiveAsync();
    Task<SystemLicense?> GetByIdAsync(Guid id);
    Task<IEnumerable<SystemLicense>> GetExpiringAsync(int withinHours);
    Task AddAsync(SystemLicense license);
    Task UpdateAsync(SystemLicense license);
    Task<int> CountActiveAsync();
}

// ❌ 禁止：Repository 包含业务规则
public interface ILicenseRepository
{
    // ❌ "是否可以续期" 是业务判断，不属于 DAL
    Task<bool> CanBeRenewedAsync(Guid licenseId);

    // ❌ "锁定前验证" 是业务规则，不属于 DAL
    Task LockIfExpiredAsync();
}
```

#### 规范查询封装：Specification 模式（轻量版）

无需引入 DDD，仅通过简单的条件对象规范复杂查询：

```csharp
// 查询条件封装（替代在 Service 中拼接 LINQ 的坏习惯）
public class AuditLogQuerySpec
{
    public string? UserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public int? StatusCode { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

// Repository 接受条件对象，而非暴露 IQueryable
public async Task<PagedResult<AuditLog>> QueryAsync(AuditLogQuerySpec spec)
{
    var query = _db.AuditLogs.AsQueryable();

    if (spec.UserId is not null)    query = query.Where(l => l.UserId == spec.UserId);
    if (spec.From is not null)      query = query.Where(l => l.CreatedAt >= spec.From);
    if (spec.To is not null)        query = query.Where(l => l.CreatedAt <= spec.To);
    if (spec.StatusCode is not null) query = query.Where(l => l.Status == spec.StatusCode);

    var total = await query.CountAsync();
    var items = await query
        .OrderByDescending(l => l.CreatedAt)
        .Skip((spec.Page - 1) * spec.PageSize)
        .Take(spec.PageSize)
        .ToListAsync();

    return new PagedResult<AuditLog>(items, total, spec.Page, spec.PageSize);
}
```

> ⚠️ **禁止将 `IQueryable<T>` 从 Repository 返回到 Service 层**，这会导致查询逻辑逃逸出 DAL，破坏边界。

---

### 3.4 横切关注点的归属

以下能力不属于任何一层，应通过独立机制实现，避免散落到各处：

| 横切关注点 | 正确实现位置 | 错误做法 |
|---|---|---|
| 请求认证 | ASP.NET Core 中间件 / MediatR 管道行为 | 在每个 Controller 手动判断 |
| 请求授权 | Policy + `[Authorize]` 特性 + 管道行为 | 在 Service 里判断角色字符串 |
| 限流 | 管道行为（RateLimitBehavior）+ Redis | 在 Controller Action 里计数 |
| 审计日志 | 管道行为（AuditBehavior）异步写入 | 在每个 Service 方法末尾手写日志 |
| 全局异常处理 | `IExceptionHandler` 中间件 | 在每个 Action 包裹 try/catch |
| 输入验证 | FluentValidation + 管道行为 | 在 Service 方法头部大量 if 判断 |
| 数据库事务 | UnitOfWork + 管道行为（TransactionBehavior） | 在 Service 里直接 `_db.Database.BeginTransaction()` |

---

## 4. 性能优化

### 4.1 数据库查询优化

#### 问题一：N+1 查询陷阱

```csharp
// ❌ 典型 N+1：每条审计日志都触发一次用户查询
var logs = await _db.AuditLogs.ToListAsync();
foreach (var log in logs)
{
    log.UserDisplayName = await _db.Users
        .Where(u => u.Id == log.UserId)
        .Select(u => u.DisplayName)
        .FirstOrDefaultAsync(); // N 次额外查询
}

// ✅ 修正：Join 一次查询或 Include 预加载
var logs = await _db.AuditLogs
    .Include(l => l.User)
    .Select(l => new AuditLogDto
    {
        Action      = l.Action,
        UserDisplay = l.User.DisplayName,
        CreatedAt   = l.CreatedAt
    })
    .ToListAsync();
```

#### 问题二：必须添加的索引

```sql
-- 审计日志表（高频查询字段）
CREATE INDEX IX_AuditLogs_UserId_CreatedAt  ON SecurityAuditLogs (UserId, CreatedAt DESC);
CREATE INDEX IX_AuditLogs_CreatedAt         ON SecurityAuditLogs (CreatedAt DESC);
CREATE INDEX IX_AuditLogs_Status            ON SecurityAuditLogs (Status);

-- 授权表
CREATE INDEX IX_Licenses_Status            ON Licenses (Status) WHERE Status = 1;

-- 硬件档案表
CREATE UNIQUE INDEX IX_HardwareProfiles_Fingerprint
    ON HardwareProfiles (Fingerprint) WHERE Status = 1;

-- 恢复令牌表
CREATE INDEX IX_RecoveryTokens_Token_ConsumedAt
    ON RecoveryTokens (Token, ConsumedAt, ExpiresAt);
```

#### 问题三：大表分页性能

```csharp
// ❌ 深分页性能极差（OFFSET 10000 需扫描前 10000 行）
var page100 = await _db.AuditLogs
    .OrderByDescending(l => l.CreatedAt)
    .Skip(10000).Take(20)
    .ToListAsync();

// ✅ 游标分页（Keyset Pagination）：用上一页最后一条记录的 ID 作为游标
public async Task<List<AuditLog>> GetPageAsync(long? lastId, int pageSize = 20)
{
    var query = _db.AuditLogs.OrderByDescending(l => l.Id);

    if (lastId.HasValue)
        query = (IOrderedQueryable<AuditLog>)query.Where(l => l.Id < lastId.Value);

    return await query.Take(pageSize).ToListAsync();
}
```

---

### 4.2 缓存策略

#### 三级缓存设计

```
请求 → [L1: 进程内 MemoryCache] → [L2: Redis 分布式缓存] → [L3: 数据库]
```

#### 各类数据的缓存策略

```csharp
public static class CachePolicy
{
    // 硬件指纹：短 TTL，变化时必须失效
    public static readonly TimeSpan HardwareFingerprint = TimeSpan.FromSeconds(30);

    // 授权状态：中等 TTL，对应后台验证间隔
    public static readonly TimeSpan LicenseStatus       = TimeSpan.FromSeconds(30);

    // 当前安全等级：极短 TTL，降级时主动失效
    public static readonly TimeSpan SecurityLevel       = TimeSpan.FromSeconds(5);

    // 用户权限：中等 TTL，角色变更时主动失效
    public static readonly TimeSpan UserPermissions     = TimeSpan.FromMinutes(5);

    // 系统配置：较长 TTL，配置更新时主动失效
    public static readonly TimeSpan SystemConfig        = TimeSpan.FromMinutes(10);

    // 审计日志（只读查询）：较长 TTL
    public static readonly TimeSpan AuditLogQuery       = TimeSpan.FromMinutes(2);
}
```

#### Cache-Aside 模式标准实现

```csharp
public class CachedLicenseService : ILicenseService
{
    private readonly ILicenseService  _inner;
    private readonly IMemoryCache     _cache;
    private const string CacheKey = "license:current:status";

    public async Task<LicenseStatus> GetStatusAsync()
    {
        if (_cache.TryGetValue(CacheKey, out LicenseStatus cached))
            return cached;

        var status = await _inner.GetStatusAsync();

        _cache.Set(CacheKey, status, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = CachePolicy.LicenseStatus,
            Priority = CacheItemPriority.High,
            // 缓存条目被驱逐时记录日志
            PostEvictionCallbacks = { new PostEvictionCallbackRegistration
            {
                EvictionCallback = (key, val, reason, state) =>
                    _logger.LogDebug("缓存 {Key} 被驱逐，原因: {Reason}", key, reason)
            }}
        });

        return status;
    }

    // 安全等级变更时主动失效
    public async Task InvalidateLicenseCacheAsync()
        => _cache.Remove(CacheKey);
}
```

#### 缓存穿透防护

```csharp
// 对查询结果为空的场景也缓存（防止缓存穿透）
if (result is null)
{
    _cache.Set(key, NullSentinel.Value, TimeSpan.FromSeconds(30));
    return null;
}
```

---

### 4.3 异步与并发优化

#### 并行执行无依赖关系的查询

```csharp
// ❌ 串行：总耗时 = t1 + t2 + t3
public async Task<SystemStatusDto> GetSystemStatusAsync()
{
    var hwStatus      = await _hardwareService.GetStatusAsync();      // 50ms
    var licenseStatus = await _licenseService.GetStatusAsync();       // 30ms
    var integrityRpt  = await _integrityService.GetLastReportAsync(); // 40ms
    // 总计约 120ms
}

// ✅ 并行：总耗时 = max(t1, t2, t3)
public async Task<SystemStatusDto> GetSystemStatusAsync()
{
    var hwTask        = _hardwareService.GetStatusAsync();
    var licenseTask   = _licenseService.GetStatusAsync();
    var integrityTask = _integrityService.GetLastReportAsync();

    await Task.WhenAll(hwTask, licenseTask, integrityTask);
    // 总计约 50ms（提升约 58%）

    return new SystemStatusDto
    {
        Hardware  = hwTask.Result,
        License   = licenseTask.Result,
        Integrity = integrityTask.Result,
    };
}
```

#### 审计日志异步化（避免阻塞主流程）

```csharp
public class AuditBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    private readonly IOutboxWriter _outboxWriter; // 使用 Outbox 确保可靠性
    private readonly ILogger<AuditBehavior<TRequest, TResponse>> _logger;

    public async Task<TResponse> Handle(TRequest request,
        RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        TResponse response;
        Exception? ex = null;

        try   { response = await next(); }
        catch (Exception e) { ex = e; throw; }
        finally
        {
            sw.Stop();
            // ✅ 快速写入 Outbox 表，复杂的签名与哈希计算由后台 Worker 异步处理
            // 避免在主请求线程中执行耗时的密码学运算
            var entry = new AuditEntry
            {
                Action     = typeof(TRequest).Name,
                DurationMs = (int)sw.ElapsedMilliseconds,
                IsSuccess  = ex is null,
                ErrorMsg   = ex?.Message,
                CreatedAt  = DateTime.UtcNow
            };
            
            try
            {
                await _outboxWriter.WriteAsync(entry, CancellationToken.None);
            }
            catch (Exception outboxEx)
            {
                _logger.LogError(outboxEx, "Audit outbox write failed");
            }
        }

        return response;
    }
}
```

---

### 4.4 连接池与资源管理

#### EF Core 连接池配置

```csharp
// Program.cs
builder.Services.AddDbContextPool<AppDbContext>(options =>
{
    options.UseSqlServer(connectionString, sql =>
    {
        sql.CommandTimeout(30);
        sql.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null
        );
    });
    // 生产环境关闭敏感数据日志
    if (!builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging(false);

}, poolSize: 128); // 连接池大小按并发量调整
```

#### 硬件指纹计算的开销控制

```csharp
// 硬件指纹计算是 CPU 密集型操作，避免阻塞线程池
public async Task<string> GetFingerprintAsync()
{
    return await Task.Run(() =>
    {
        // CPU 密集型操作移到后台线程
        var cpu   = GetCpuId();
        var board = GetMotherboardSerial();
        var disk  = GetDiskSerial();
        var mac   = GetMacAddress();
        return ComputeSha256($"{cpu}|{board}|{disk}|{mac}");
    });
}
```

---

### 4.5 API 响应优化

#### 启用响应压缩

```csharp
builder.Services.AddResponseCompression(opts =>
{
    opts.EnableForHttps = true;
    opts.Providers.Add<BrotliCompressionProvider>();
    opts.Providers.Add<GzipCompressionProvider>();
    opts.MimeTypes = ResponseCompressionDefaults.MimeTypes
        .Concat(new[] { "application/json" });
});
```

#### 输出缓存（只读查询端点）

```csharp
// 系统状态端点：5 秒缓存，降低轮询压力
[HttpGet("status")]
[OutputCache(Duration = 5, VaryByHeaderNames = new[] { "Authorization" })]
public async Task<IActionResult> GetStatus() { ... }

// 审计日志查询：依查询参数区分缓存
[HttpGet("audit/logs")]
[OutputCache(Duration = 30, VaryByQueryKeys = new[] { "page", "userId", "from", "to" })]
public async Task<IActionResult> GetLogs([FromQuery] AuditLogQuerySpec spec) { ... }
```

---

### 4.6 CQRS 读写分离

读请求通过只读副本与投影 DTO 提升性能，写请求保持事务一致性与审计完整性。

```csharp
public class UserQueryService
{
    private readonly ReadOnlyDbContext _readDb;
    private readonly IDistributedCache _cache;

    public async Task<UserDto?> GetUserAsync(int userId)
    {
        return await _cache.GetOrSetAsync(
            $"user:{userId}",
            async () => await _readDb.Users
                .AsNoTracking()
                .Select(u => new UserDto(u.Id, u.Name, u.Email))
                .FirstOrDefaultAsync(u => u.Id == userId),
            TimeSpan.FromHours(1)
        );
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Result>
{
    private readonly ApplicationDbContext _db;
    private readonly IMediator _mediator;

    public async Task<Result> Handle(UpdateUserCommand cmd, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync(new object[] { cmd.UserId }, ct);
        if (user is null) return Result.Fail("UserNotFound");
        user.Update(cmd.Name, cmd.Email);
        await _db.SaveChangesAsync(ct);
        await _mediator.Publish(new UserUpdatedEvent(cmd.UserId), ct);
        return Result.Success();
    }
}
```

---

### 4.7 缓存预热与自适应 TTL

启动阶段预热核心数据，运行阶段根据访问频次动态调整 TTL。

```csharp
public class CacheWarmer : IHostedService
{
    private readonly AppDbContext _db;
    private readonly IDistributedCache _cache;

    public async Task StartAsync(CancellationToken ct)
    {
        var configs = await _db.SystemConfigs.ToListAsync(ct);
        await _cache.SetAsync("system:config", configs, TimeSpan.FromHours(6), ct);

        var activeUsers = await _db.Users
            .Where(u => u.LastLoginTime > DateTime.UtcNow.AddDays(-7))
            .ToListAsync(ct);

        foreach (var user in activeUsers)
            await _cache.SetAsync($"user:{user.Id}", user, TimeSpan.FromHours(2), ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}

public class AdaptiveCacheService
{
    private readonly IDistributedCache _cache;
    private readonly IHitCounter _hits;

    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T?>> factory, CancellationToken ct)
    {
        var cached = await _cache.GetAsync<T>(key, ct);
        if (cached is not null)
        {
            await _hits.IncrementAsync(key, ct);
            return cached;
        }

        var value = await factory();
        if (value is null) return default;

        var hitCount = await _hits.GetAsync(key, ct);
        var ttl = hitCount switch
        {
            > 1000 => TimeSpan.FromHours(24),
            > 100 => TimeSpan.FromHours(6),
            > 10 => TimeSpan.FromHours(1),
            _ => TimeSpan.FromMinutes(15)
        };

        await _cache.SetAsync(key, value, ttl, ct);
        return value;
    }
}
```

---

### 4.8 慢查询监控

通过拦截器捕获慢查询并上报指标与告警。

```csharp
public class SlowQueryInterceptor : DbCommandInterceptor
{
    private readonly ILogger _logger;
    private readonly IAlertService _alertService;
    private readonly IMetrics _metrics;

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken ct)
    {
        var duration = eventData.Duration.TotalMilliseconds;
        if (duration >= 1000)
        {
            _logger.LogWarning("SlowQuery {Duration} {Sql}", duration, command.CommandText);
            await _alertService.SendSlowQueryAlertAsync(command.CommandText, duration, ct);
            _metrics.RecordSlowQuery(command.CommandText, duration);
        }

        return await base.ReaderExecutedAsync(command, eventData, result, ct);
    }
}
```

```promql
rate(slow_queries_total[1m])
topk(10, slow_queries_duration_seconds)
increase(slow_queries_total[1h])
```

## 5. 系统容灾


### 5.1 熔断器（Circuit Breaker）

本系统当前的 `HardwareGuardBehavior` 实现了安全等级拦截，但缺少对外部依赖（授权服务器、Redis）的熔断保护。

#### 完整的熔断状态机

```
                   失败次数 ≥ 阈值
  [Closed 正常] ─────────────────▶ [Open 熔断]
        ▲                               │
        │  探测成功                      │ 冷却时间到期
        │                               ▼
        └────────────── [Half-Open 半开]
                         (允许少量请求探测)
```

#### 对外部依赖的熔断配置

```csharp
// 授权刷新服务熔断（网络不稳定时不影响本地业务）
builder.Services.AddHttpClient<ILicenseRefreshClient, LicenseRefreshClient>()
    .AddStandardResilienceHandler(options =>
    {
        options.CircuitBreaker.FailureRatio            = 0.5;  // 50% 失败率触发熔断
        options.CircuitBreaker.MinimumThroughput       = 5;    // 最少 5 次请求才统计
        options.CircuitBreaker.SamplingDuration        = TimeSpan.FromSeconds(30);
        options.CircuitBreaker.BreakDuration           = TimeSpan.FromSeconds(60);
        options.Retry.MaxRetryAttempts                 = 3;
        options.Retry.BackoffType                      = DelayBackoffType.Exponential;
        options.TotalRequestTimeout.Timeout            = TimeSpan.FromSeconds(10);
    });

// Redis 熔断（Redis 不可用时降级为 MemoryCache）
builder.Services.AddResilienceEnricher();
```

#### 熔断降级策略

```csharp
public class LicenseRefreshService
{
    public async Task<bool> TryRefreshAsync()
    {
        try
        {
            return await _client.RefreshAsync();
        }
        catch (BrokenCircuitException)
        {
            // 授权服务熔断：启用宽限期，系统继续运行
            _logger.LogWarning("授权刷新服务熔断，进入宽限期模式");
            await _securityLevelService.EnsureAtMostAsync(SecurityLevel.Elevated);
            return false; // 宽限期内不中断服务
        }
        catch (TimeoutRejectedException)
        {
            _logger.LogWarning("授权刷新超时，将在下次周期重试");
            return false;
        }
    }
}
```

#### 5.1.1 功能降级矩阵

| 触发条件 | 降级动作 | 适用范围 | 影响与恢复 |
|----------|----------|----------|------------|
| Redis 不可用或超时 | 缓存退化为内存缓存 | 读多写少场景 | 重连成功后自动恢复 |
| 授权服务熔断 | 进入宽限期模式 | 核心业务 | 宽限期结束触发强校验 |
| 高峰期延迟飙升 | 启用只读或削减非关键行为 | 查询链路 | 负载下降后逐步恢复 |
| 外部依赖失败率升高 | 关闭非关键模块 | 辅助功能 | 依赖稳定后重启模块 |

降级触发顺序：

1. 自动降级：按预设阈值触发最小影响路径
2. 人工干预：运营或应急负责人手动切换策略
3. 恢复验证：通过健康检查后逐步放量恢复

---

### 5.2 数据库容灾

#### 写操作重试策略

```csharp
// EF Core 已内置重试，但需正确配置幂等性
public async Task<bool> CreateLockRecordAsync(LockRecord record)
{
    // record.Id 使用客户端生成的 Guid，保证重试幂等
    record.Id = record.Id == Guid.Empty ? Guid.NewGuid() : record.Id;

    int attempts = 0;
    while (attempts < 3)
    {
        try
        {
            await _repo.AddAsync(record);
            return true;
        }
        catch (DbUpdateException ex) when (IsTransient(ex))
        {
            attempts++;
            await Task.Delay(TimeSpan.FromMilliseconds(200 * attempts));
        }
    }
    return false;
}
```

#### 读写分离架构（中大型部署）

```csharp
// 双 DbContext 策略：写走主库，读走只读副本
public class AppDbContext : DbContext { }           // 主库（写）

public class ReadOnlyDbContext : AppDbContext       // 只读副本（读）
{
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlServer(readReplicaConnectionString);
        // 只读副本禁止写操作
        options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }
}

// Repository 区分读写上下文
public class AuditLogRepository
{
    private readonly AppDbContext         _writeDb;
    private readonly ReadOnlyDbContext    _readDb;

    public Task AddAsync(AuditLog log)              => WriteWith(_writeDb, log);
    public Task<PagedResult<AuditLog>> QueryAsync() => QueryWith(_readDb);
}
```

#### 审计日志归档策略

```csharp
// 定时归档（每月执行，防止主表膨胀）
public class AuditLogArchiveJob : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var cutoff = DateTime.UtcNow.AddDays(-_options.RetentionDays); // 默认 365 天

        // 批量迁移到归档表，避免长事务锁表
        const int batchSize = 1000;
        int archived;
        do
        {
            archived = await _db.Database.ExecuteSqlRawAsync("""
                INSERT INTO AuditLogsArchive
                SELECT TOP (@batchSize) * FROM SecurityAuditLogs
                WHERE CreatedAt < @cutoff;

                DELETE FROM SecurityAuditLogs
                WHERE Id IN (
                    SELECT TOP (@batchSize) Id FROM SecurityAuditLogs
                    WHERE CreatedAt < @cutoff
                );
                """, batchSize, cutoff);

            await Task.Delay(100); // 批次间休眠，避免 IO 峰值
        } while (archived == batchSize);
    }
}
```

---

### 5.3 硬件绑定的容灾设计

当前设计中，硬件绑定是单点强依赖。以下场景需要容灾预案：

#### 场景 1：硬件临时故障（传感器失效）

```csharp
public async Task<HardwareValidationResult> ValidateWithToleranceAsync()
{
    var current  = await GetFingerprintAsync();
    var stored   = await _repo.GetActiveFingerprintAsync();

    if (current == stored)
        return HardwareValidationResult.Valid;

    // 组件级比较，允许次要组件（网卡）变化
    var diff = CompareComponents(current, stored);

    var criticalChanged = diff.Any(c =>
        c.Component == HardwareComponent.CPU ||
        c.Component == HardwareComponent.Motherboard);

    if (!criticalChanged && diff.Count <= 1)
    {
        // 次要组件变化：Elevated 等级 + 记录告警，不直接锁定
        await _securityLevelService.UpgradeToAsync(SecurityLevel.Elevated);
        await _alertService.SendAsync(AlertLevel.Warning, $"硬件次要变更: {diff}");
        return HardwareValidationResult.MinorChange;
    }

    // 核心组件变化：锁定系统
    await _securityLevelService.UpgradeToAsync(SecurityLevel.Locked);
    return HardwareValidationResult.CriticalChange;
}
```

#### 场景 2：计划内硬件迁移

```
管理员流程：
1. 调用 POST /api/hardware/migration/start（生成迁移令牌，有效期 24h）
2. 在新硬件上启动服务，携带迁移令牌
3. 系统自动完成指纹更新 + 锁定记录 + 审计日志
4. 旧指纹标记为 Superseded（不删除，保留历史）
```

---

### 5.4 授权服务离线容灾

```
授权服务可用性策略：

┌─────────────────────────────────────────────────────────────────┐
│ 本地授权文件有效（未过期）                                         │
│   → SecurityLevel.Normal，正常运行                               │
├─────────────────────────────────────────────────────────────────┤
│ 本地授权文件即将过期（< 72h），网络授权服务不可用                    │
│   → SecurityLevel.Elevated，后台持续重试，通知管理员               │
├─────────────────────────────────────────────────────────────────┤
│ 本地授权文件已过期，进入宽限期（GracePeriodHours=72）               │
│   → SecurityLevel.Degraded，限制功能，强提醒                      │
├─────────────────────────────────────────────────────────────────┤
│ 宽限期满，授权服务仍不可用                                         │
│   → SecurityLevel.Locked，只读模式，等待人工干预                   │
└─────────────────────────────────────────────────────────────────┘
```

---

### 5.5 缓存雪崩与穿透防护

#### 防雪崩：TTL 抖动

```csharp
// ❌ 所有缓存同时过期 → 雪崩
_cache.Set(key, value, TimeSpan.FromMinutes(5));

// ✅ 添加随机抖动，错开过期时间
private static readonly Random _rng = Random.Shared;
public static TimeSpan WithJitter(TimeSpan baseTtl, double jitterFraction = 0.2)
{
    var jitter = baseTtl.TotalSeconds * jitterFraction * _rng.NextDouble();
    return baseTtl.Add(TimeSpan.FromSeconds(jitter));
}

_cache.Set(key, value, WithJitter(TimeSpan.FromMinutes(5)));
```

#### 防击穿：单请求重建（Semaphore 锁）

```csharp
// 热点 Key 过期时，只允许一个请求重建缓存，其余等待
private readonly SemaphoreSlim _rebuildLock = new(1, 1);

public async Task<LicenseStatus> GetWithSingleRebuildAsync()
{
    if (_cache.TryGetValue(CacheKey, out LicenseStatus cached))
        return cached;

    await _rebuildLock.WaitAsync();
    try
    {
        // 双重检查：等锁期间可能已被其他线程重建
        if (_cache.TryGetValue(CacheKey, out cached))
            return cached;

        var fresh = await _licenseService.GetStatusAsync();
        _cache.Set(CacheKey, fresh, WithJitter(CachePolicy.LicenseStatus));
        return fresh;
    }
    finally
    {
        _rebuildLock.Release();
    }
}
```

---

### 5.6 健康检查与存活探针

```csharp
// Program.cs：注册分层健康检查
builder.Services.AddHealthChecks()
    // 核心依赖：不健康则 Kubernetes 重启 Pod
    .AddDbContextCheck<AppDbContext>("database",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "critical", "readiness" })

    // 重要依赖：降级但不重启
    .AddRedis(redisConnectionString, "redis",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "cache", "readiness" })

    // 自定义业务健康检查
    .AddCheck<HardwareHealthCheck>("hardware",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "business", "liveness" })
    .AddCheck<LicenseHealthCheck>("license",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "business", "liveness" })
    .AddCheck<IntegrityHealthCheck>("integrity",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "critical", "liveness" });

// 暴露端点（Kubernetes 使用不同标签区分探针）
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("liveness"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("readiness"),
});
```

```csharp
// 自定义授权健康检查示例
public class LicenseHealthCheck : IHealthCheck
{
    private readonly ILicenseService _licenseService;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken ct)
    {
        try
        {
            var status = await _licenseService.GetStatusAsync();
            var data = new Dictionary<string, object>
            {
                ["expiresAt"]      = status.ExpiresAt,
                ["hoursRemaining"] = status.HoursUntilExpiry,
                ["isInGracePeriod"]= status.IsInGracePeriod
            };

            if (status.IsExpired && !status.IsInGracePeriod)
                return HealthCheckResult.Unhealthy("授权已过期且超出宽限期", data: data);

            if (status.HoursUntilExpiry < 24)
                return HealthCheckResult.Degraded("授权即将过期", data: data);

            return HealthCheckResult.Healthy("授权有效", data: data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("授权检查异常", ex);
        }
    }
}
```

---

### 5.7 优雅停机（Graceful Shutdown）

```csharp
// Program.cs
builder.Services.Configure<HostOptions>(opts =>
{
    // 给进行中的请求 30 秒完成时间
    opts.ShutdownTimeout = TimeSpan.FromSeconds(30);
});

// 后台服务：实现停机信号感知
public class IntegrityCheckBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _integrityService.PerformCheckAsync();
                // ✅ 将 stoppingToken 传递给所有异步操作
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // 正常停机，不记录错误
                _logger.LogInformation("完整性检查服务正常停止");
                break;
            }
        }
    }
}
```

---

## 6. 系统安全性设计

### 6.1 身份认证体系

#### 认证方式

| 认证方式 | 适用场景 | 安全性级别 |
|----------|----------|------------|
| JWT Token | API 调用 | 高 |
| API Key | 服务间调用 | 中高 |
| 双因素认证 (2FA) | 高敏感操作 | 极高 |

#### JWT Token 策略

```csharp
public class JwtTokenOptions
{
    public string SecretKey { get; set; }          // 至少 256 位
    public string Issuer   { get; set; }           // 签发方
    public string Audience { get; set; }           // 接收方
    public TimeSpan Expiration { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan RefreshTokenExpiration { get; set; } = TimeSpan.FromDays(7);
}

public class TokenService
{
    public string GenerateAccessToken(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Permissions", string.Join(",", user.Permissions))
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        return new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(_options.Expiration),
            signingCredentials: creds
        ).RawData;
    }
}
```

#### Token 刷新机制

```csharp
public class RefreshTokenService
{
    public async Task<TokenPair> RefreshTokenAsync(string refreshToken)
    {
        var stored = await _refreshTokenRepo.GetValidTokenAsync(refreshToken);
        if (stored is null || stored.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedException("无效的刷新令牌");

        var user = await _userService.GetByIdAsync(stored.UserId);
        var newAccessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = GenerateRandomToken();

        await _refreshTokenRepo.RevokeAsync(refreshToken);
        await _refreshTokenRepo.CreateAsync(newRefreshToken, user.Id);

        return new TokenPair(newAccessToken, newRefreshToken);
    }
}
```

---

### 6.2 权限控制体系

#### 基于角色的访问控制 (RBAC)

```csharp
public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }
    public PermissionRequirement(string permission) => Permission = permission;
}

public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var permissions = context.User.FindFirst("Permissions")?.Value;
        if (permissions?.Split(',').Contains(requirement.Permission) == true)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

#### 权限层级

```
超级管理员 (SuperAdmin)
    │
    ├── 系统管理员 (SystemAdmin)
    │       ├── 用户管理
    │       ├── 角色配置
    │       └── 审计查看
    │
    ├── 运维管理员 (OpsAdmin)
    │       ├── 系统锁定/恢复
    │       ├── 硬件管理
    │       └── 配置修改
    │
    └── 普通用户 (User)
            ├── 业务操作
            └── 状态查询
```

#### 细粒度权限定义

```csharp
public static class Permissions
{
    // 系统管理
    public const string System_Lock = "system.lock";
    public const string System_Recover = "system.recover";
    public const string System_Config = "system.config";
    
    // 硬件管理
    public const string Hardware_View = "hardware.view";
    public const string Hardware_Migration = "hardware.migration";
    
    // 授权管理
    public const string License_View = "license.view";
    public const string License_Refresh = "license.refresh";
    
    // 审计查看
    public const string Audit_View = "audit.view";
    public const string Audit_Export = "audit.export";
}
```

---

### 6.3 API 安全防护

#### 请求限流 (Rate Limiting)

```csharp
public class RateLimitOptions
{
    public int AdminLimit_PermitLimit { get; set; } = 1000;
    public int AdminLimit_WindowSeconds { get; set; } = 60;
    
    public int WriteLimit_PermitLimit { get; set; } = 100;
    public int WriteLimit_WindowSeconds { get; set; } = 60;
    
    public int DefaultLimit_PermitLimit { get; set; } = 500;
    public int DefaultLimit_WindowSeconds { get; set; } = 60;
}

public class DistributedRateLimiter
{
    private readonly IRedisClient _redis;

    public async Task<bool> TryAcquireAsync(string key, int limit, int windowSeconds)
    {
        var current = await _redis.IncrementAsync(key);
        if (current == 1)
            await _redis.ExpireAsync(key, windowSeconds);

        return current <= limit;
    }
}
```

#### IP 黑名单/白名单

```csharp
public class IpWhitelistMiddleware
{
    private readonly HashSet<string> _whitelist;

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString();
        
        if (!_whitelist.Contains(clientIp))
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsync("IP不在白名单中");
            return;
        }

        await _next(context);
    }
}
```

#### 请求签名防篡改

```csharp
public class RequestSignatureValidator
{
    public bool ValidateSignature(HttpRequest request, string signature, string secret)
    {
        var timestamp = request.Headers["X-Timestamp"].FirstOrDefault();
        var nonce = request.Headers["X-Nonce"].FirstOrDefault();
        
        var expectedSignature = ComputeHmacSha256(
            $"{request.Path}{request.Method}{timestamp}{nonce}",
            secret
        );

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(signature),
            Encoding.UTF8.GetBytes(expectedSignature)
        );
    }
}
```

---

### 6.4 敏感操作二次验证

```csharp
// 高敏感操作需要二次验证
public class SensitiveOperationAttribute : Attribute
{
    public VerificationLevel Level { get; }
    public SensitiveOperationAttribute(VerificationLevel level) => Level = level;
}

public enum VerificationLevel
{
    None = 0,
    Password = 1,        // 验证密码
    OTP = 2,             // 动态令牌
    HardwareKey = 3      // 硬件绑定验证
}

public class SensitiveOperationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var attr = typeof(TRequest).GetCustomAttribute<SensitiveOperationAttribute>();
        if (attr is null) return await next();

        var userId = _http.HttpContext.User.GetUserId();
        var verificationType = attr.Level;

        switch (verificationType)
        {
            case VerificationLevel.Password:
                await VerifyPasswordAsync(userId, request.Password);
                break;
            case VerificationLevel.OTP:
                await VerifyOtpAsync(userId, request.OtpCode);
                break;
            case VerificationLevel.HardwareKey:
                await VerifyHardwareKeyAsync(userId, request.HardwareToken);
                break;
        }

        return await next();
    }
}

// 使用示例
[SensitiveOperation(VerificationLevel.OTP)]
public record RecoverSystemCommand(string Token, string OtpCode, string AdminKey)
    : IRequest<bool>, IRecoveryCommand;
```

---

### 6.5 JWT 黑名单机制

```csharp
public class JwtBlacklistService
{
    private readonly IDistributedCache _redis;

    public Task RevokeAsync(string jti, TimeSpan ttl, CancellationToken ct)
        => _redis.SetAsync($"blacklist:{jti}", "revoked", ttl, ct);

    public Task<bool> IsRevokedAsync(string jti, CancellationToken ct)
        => _redis.ExistsAsync($"blacklist:{jti}", ct);
}

public class AuthenticationBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var jti = _http.HttpContext.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (!string.IsNullOrWhiteSpace(jti) && await _blacklist.IsRevokedAsync(jti, ct))
            throw new UnauthorizedException("Token已被撤销");

        return await next();
    }
}
```

黑名单查询以 Redis 为权威存储。若引入 L1 本地缓存，必须采用短 TTL 与主动失效机制（如 Pub/Sub 或 Keyspace 通知）保证多实例一致性；默认建议关闭黑名单 L1 缓存，避免撤销令牌在其他实例上出现延迟生效。

---

### 6.6 设备指纹绑定

```csharp
public class DeviceFingerprintValidator
{
    private readonly IDistributedCache _cache;
    private readonly INotificationService _notification;
    private readonly IAuditLogger _audit;

    public async Task<bool> ValidateAsync(string userId, string fingerprint, CancellationToken ct)
    {
        var trusted = await _cache.GetAsync<List<string>>($"devices:{userId}", ct) ?? new();
        if (!trusted.Contains(fingerprint))
        {
            await _notification.SendDeviceVerificationAsync(userId, ct);
            await _audit.LogAsync(new AuditEntry
            {
                Action = "NewDeviceLogin",
                UserId = userId,
                Detail = fingerprint,
                Severity = "High"
            }, ct);
            return false;
        }
        return true;
    }
}
```

---

### 6.7 云原生硬件绑定

```csharp
public class CloudNativeHardwareGuard
{
    private readonly IKubernetesClient _k8s;

    public async Task<bool> ValidateAsync(HardwareFingerprint fingerprint, CancellationToken ct)
    {
        var environment = DetectEnvironment();
        return environment switch
        {
            DeploymentEnvironment.OnPremise => await ValidateStrictAsync(fingerprint, ct),
            DeploymentEnvironment.Kubernetes => await ValidateNodeLabelAsync(fingerprint, ct),
            DeploymentEnvironment.Serverless => true,
            _ => false
        };
    }

    private async Task<bool> ValidateNodeLabelAsync(HardwareFingerprint fingerprint, CancellationToken ct)
    {
        var nodeLabel = await _k8s.GetNodeLabelAsync("insight-node-id", ct);
        return fingerprint.NodeId == nodeLabel;
    }
}
```

## 7. 系统自身完整性保障


### 7.1 完整性检测机制

#### 完整性检查类型

| 检查类型 | 检查内容 | 检查频率 | 响应动作 |
|----------|----------|----------|----------|
| 文件哈希 | 关键文件 SHA256 | 每小时 | 告警 + 记录 |
| 配置文件 | 配置项完整性 | 每次启动 | 锁定系统 |
| 数字签名 | 程序集签名验证 | 每小时 | 告警 |
| 注册表/关键路径 | 关键注册表项 | 每小时 | 降级/锁定 |
| 运行时检测 | 内存注入检测 | 实时 | 立即锁定 |

#### 文件完整性检查

```csharp
public interface IIntegrityCheckService
{
    Task<IntegrityCheckResult> PerformFullCheckAsync();
    Task<IntegrityCheckResult> PerformQuickCheckAsync();
}

public class IntegrityCheckService : IIntegrityCheckService
{
    private readonly IFileHashRepository _hashRepo;
    private readonly ILicenseService _licenseService;

    public async Task<IntegrityCheckResult> PerformFullCheckAsync()
    {
        var results = new List<ComponentCheckResult>();
        
        // 1. 关键文件哈希校验
        results.Add(await CheckCriticalFilesAsync());
        
        // 2. 配置文件完整性
        results.Add(await CheckConfigurationAsync());
        
        // 3. 程序集签名验证
        results.Add(await CheckAssemblySignaturesAsync());
        
        // 4. 内存注入检测
        results.Add(await CheckMemoryIntegrityAsync());

        var isValid = results.All(r => r.IsValid);
        
        if (!isValid)
        {
            var failedComponents = results.Where(r => !r.IsValid).ToList();
            await HandleIntegrityFailureAsync(failedComponents);
        }

        return new IntegrityCheckResult(isValid, results);
    }

    private async Task<ComponentCheckResult> CheckCriticalFilesAsync()
    {
        var criticalPaths = new[]
        {
            "bin/Insight.Web.dll",
            "bin/Insight.BLL.dll",
            "config/security.json",
            "config/license.key"
        };

        var failures = new List<string>();
        
        foreach (var path in criticalPaths)
        {
            var currentHash = await ComputeFileHashAsync(path);
            var storedHash = await _hashRepo.GetStoredHashAsync(path);
            
            if (!string.Equals(currentHash, storedHash, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"文件 {path} 哈希不匹配");
            }
        }

        return new ComponentCheckResult("CriticalFiles", failures.Count == 0, failures);
    }
}
```

#### 基线哈希存储（安全位置）

```csharp
public class SecureBaselineStore
{
    private readonly IProtectedData _protectedData;
    
    // 基线哈希存储在受保护的存储中
    public async Task StoreBaselineAsync(Dictionary<string, string> fileHashes)
    {
        var json = JsonSerializer.Serialize(fileHashes);
        var encrypted = _protectedData.Protect(json, purpose: "IntegrityBaseline");
        await _secureStorage.SaveAsync("integrity_baseline.json", encrypted);
    }

    public async Task<Dictionary<string, string>> LoadBaselineAsync()
    {
        var encrypted = await _secureStorage.ReadAsync("integrity_baseline.json");
        var json = _protectedData.Unprotect(encrypted, purpose: "IntegrityBaseline");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
    }
}
```

---

### 7.2 防篡改机制

#### 代码签名验证

```csharp
public class AssemblySignatureValidator
{
    public bool ValidateAssemblySignature(Assembly assembly)
    {
        var name = assembly.GetName();
        
        // 检查是否有强名称签名
        if (AssemblyNameFlags.None != (name.Flags & AssemblyNameFlags.PublicKeyTokenNull))
        {
            try
            {
                // 验证签名
                return assembly.Verify();
            }
            catch (StrongNameException)
            {
                return false;
            }
        }

        return false; // 无签名视为不安全
    }
}
```

#### 运行时自我检测

```csharp
public class RuntimeIntegrityMonitor : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CheckRuntimeIntegrityAsync();
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task CheckRuntimeIntegrityAsync()
    {
        // 检测调试器
        if (Debugger.IsAttached)
        {
            await _alertService.SendAsync(AlertLevel.Critical, "检测到调试器附着");
            await _licenseService.DowngradeAsync(SecurityLevel.Locked);
        }

        // 检测虚拟机/沙箱
        if (IsRunningInVirtualMachine())
        {
            await _alertService.SendAsync(AlertLevel.Warning, "检测到虚拟机环境");
        }

        // 检测内存修改
        if (DetectMemoryModification())
        {
            await _licenseService.LockAsync(LockType.Tampering, "检测到内存篡改");
        }
    }

    private bool IsRunningInVirtualMachine()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\Scsi\Scsi Port 0");
        var vendor = key?.GetValue("VendorId")?.ToString();
        return vendor?.Contains("VMWARE") == true || vendor?.Contains("VIRTUAL") == true;
    }
}
```

---

### 7.3 完整性降级策略

```csharp
public class IntegrityDegradationStrategy
{
    public async Task HandleIntegrityFailureAsync(List<ComponentCheckResult> failures)
    {
        var critical = failures.Where(f => f.IsCritical).ToList();
        var warning = failures.Where(f => !f.IsCritical).ToList();

        if (critical.Any())
        {
            // 核心组件异常：立即锁定
            await _licenseService.LockAsync(
                LockType.IntegrityFailure,
                $"核心完整性检查失败: {string.Join(", ", critical.Select(f => f.Component))}"
            );
            
            await _alertService.SendCriticalAsync("系统已锁定：检测到核心组件被篡改");
        }
        else if (warning.Any())
        {
            // 仅警告组件：降级运行
            await _licenseService.DowngradeAsync(SecurityLevel.Elevated);
            
            await _alertService.SendAsync(
                AlertLevel.Warning,
                $"系统降级运行：检测到 {warning.Count} 项配置变更"
            );
            
            // 记录详细日志供审计
            foreach (var f in failures)
                _logger.LogWarning("完整性检查失败 - {Component}: {Details}", 
                    f.Component, string.Join("; ", f.Failures));
        }
    }
}
```

---

## 8. 数据安全设计

### 8.1 数据分类与保护级别

| 数据级别 | 典型数据 | 保护措施 |
|----------|----------|----------|
| **机密** | 授权密钥、密钥材料 | 加密存储 + 严格访问控制 + 审计 |
| **敏感** | 用户密码、API Key | 哈希存储 + 访问控制 + 审计 |
| **内部** | 业务数据、配置 | 访问控制 + 操作审计 |
| **公开** | 健康检查、公开接口 | 无特殊保护 |

---

### 8.2 数据加密

#### 静态数据加密 (Encryption at Rest)

```csharp
// 关键字段加密
public class EncryptedAttribute : Attribute { }

// 使用 Microsoft.AspNetCore.DataProtection
public class DataEncryptionService
{
    private readonly IDataProtector _protector;

    public string Encrypt(string plainText)
    {
        return _protector.Protect(plainText);
    }

    public string Decrypt(string encryptedText)
    {
        return _protector.Unprotect(encryptedText);
    }
}

// 实体中的敏感字段自动加密
public class SystemLicense
{
    public int Id { get; set; }
    
    [Encrypted]
    public string LicenseKey { get; set; }      // 加密存储
    
    public string HardwareId { get; set; }       // 可公开
    public SecurityLevel SecurityLevel { get; set; }
}

// 拦截器自动加解密
public class EncryptionInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, 
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            foreach (var prop in entry.Properties)
            {
                if (prop.Metadata.PropertyInfo?.GetCustomAttribute<EncryptedAttribute>() != null)
                {
                    // 写入前加密
                    if (prop.CurrentValue is string plainText && !string.IsNullOrEmpty(plainText))
                    {
                        prop.CurrentValue = _encryptionService.Encrypt(plainText);
                    }
                }
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
```

#### 传输加密 (Encryption in Transit)

```csharp
// Program.cs
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5000);
    options.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.UseHttps(new HttpsConnectionAdapterOptions
        {
            ServerCertificate = LoadCertificate(),  // TLS 1.3
            SslProtocols = SslProtocols.Tls13 | SslProtocols.Tls12
        });
    });
});

// 强制 HTTPS
app.UseHttpsRedirection();
app.UseHsts(options =>
{
    options.MaxAge(TimeSpan.FromDays(365));
    options.IncludeSubDomains();
    options.Preload();
});
```

---

### 8.3 密钥管理

#### 分层密钥架构

```
┌─────────────────────────────────────────────┐
│           主密钥 (Master Key)                │
│     存储在安全硬件 / Azure Key Vault        │
└─────────────────┬───────────────────────────┘
                  │ 派生
                  ▼
┌─────────────────────────────────────────────┐
│         数据加密密钥 (DEK)                   │
│    每个租户/表/字段 可用不同 DEK             │
└─────────────────┬───────────────────────────┘
                  │ 加密
                  ▼
┌─────────────────────────────────────────────┐
│         加密数据 (Encrypted Data)           │
└─────────────────────────────────────────────┘
```

#### 密钥轮换

```csharp
public class KeyRotationService
{
    public async Task RotateDataEncryptionKeyAsync()
    {
        var oldKey = await _keyStore.GetCurrentKeyAsync("dek");
        var newKey = GenerateNewKey();
        
        // 1. 用主密钥加密新 DEK
        var encryptedNewKey = _masterKey.Encrypt(newKey);
        
        // 2. 重新加密所有数据（渐进式）
        await ReEncryptDataAsync(oldKey, newKey);
        
        // 3. 存储新 DEK
        await _keyStore.StoreKeyAsync("dek", encryptedNewKey, KeyVersion + 1);
        
        // 4. 记录密钥轮换审计
        await _auditRepo.LogAsync("KEY_ROTATION", DateTime.UtcNow);
    }
}
```

#### 8.3.1 硬件安全模块（HSM）集成

金融级系统必须使用硬件安全模块（HSM）保护密钥材料：

```
┌─────────────────────────────────────────────────────────────────┐
│                      密钥分层架构（金融级）                       │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────┐                                                │
│  │  外部 HSM    │  ← 主密钥（Master Key）                        │
│  │ (Azure HSM/  │    存储在 FIPS 140-2 Level 3+ 硬件中           │
│  │  AWS CloudHSM)│   永不导出硬件                                │
│  └──────┬──────┘                                                │
│         │ 派生                                                  │
│         ▼                                                       │
│  ┌─────────────┐     ┌─────────────┐                            │
│  │  软件密钥库  │     │  内存缓存    │                            │
│  │ (AKV/本地)  │     │ (工作密钥)   │                            │
│  │  加密存储   │     │ 短期存在     │                             │
│  └─────────────┘     └─────────────┘                            │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

```csharp
public class HsmKeyProtectionService : IKeyProtectionService
{
    private readonly HsmOptions _options;
    private readonly IAzureKeyVaultClient _akvClient;

    // 密钥在 HSM 中的存储路径
    private const string MasterKeyName = "insight-master-key";
    private const string KeyCollectionName = "insight-key-collection";

    public async Task<byte[]> UnwrapKeyAsync(byte[] encryptedKey)
    {
        // HSM 中解包密钥（密钥永不离开 HSM）
        var unwrappedKey = await _akvClient.UnwrapKeyAsync(
            KeyCollectionName,
            MasterKeyName,
            encryptedKey,
            KeyWrapAlgorithm.RSA_OAEP);

        return unwrappedKey;
    }

    public async Task<byte[]> WrapKeyAsync(byte[] keyToProtect)
    {
        // HSM 中打包密钥
        return await _akvClient.WrapKeyAsync(
            KeyCollectionName,
            MasterKeyName,
            keyToProtect,
            KeyWrapAlgorithm.RSA_OAEP);
    }

    // 在 HSM 中生成密钥对
    public async Task<HsmKeyInfo> GenerateKeyPairAsync(string keyName, KeyType keyType)
    {
        var key = await _akvClient.CreateKeyAsync(keyName, new KeyCreateParameters
        {
            KeyType = keyType switch
            {
                KeyType.Signing => JsonWebKeyType.Rsa,
                KeyType.Encryption => JsonWebKeyType.Rsa,
                _ => throw new ArgumentException("Unsupported key type")
            },
            KeyOps = new[]
            {
                KeyOperations.Sign,
                KeyOperations.Verify,
                KeyOperations.Encrypt,
                KeyOperations.Decrypt
            },
            Attributes = new KeyAttributes
            {
                Enabled = true,
                ExpiresOn = DateTime.UtcNow.AddYears(1),
                NotBefore = DateTime.UtcNow,
                Exportable = false  // 关键：禁止导出私钥
            }
        });

        return new HsmKeyInfo
        {
            KeyId = key.KeyIdentifier.Identifier,
            KeyName = keyName,
            CreatedOn = key.Properties.Created.Value,
            ExpiresOn = key.Properties.Expires.Value,
            KeyType = keyType
        };
    }
}
```

#### 8.3.2 FIPS 140-2 合规要求

```csharp
public class FipsComplianceOptions
{
    // FIPS 140-2 安全级别
    public enum FipsLevel
    {
        Level1 = 1,  // 软件模块
        Level2 = 2,  // 物理安全
        Level3 = 3,  // 抗物理攻击（金融级要求）
        Level4 = 4   // 最高级别
    }

    // 本系统要求：Level 3
    public FipsLevel MinimumLevel { get; set; } = FipsLevel.Level3;

    // 加密算法白名单
    public static readonly string[] ApprovedAlgorithms = new[]
    {
        "AES-256-GCM",
        "RSA-2048",
        "RSA-4096",
        "ECDSA-P256",
        "ECDSA-P384",
        "SHA-256",
        "SHA-384",
        "SHA-512"
    };
}

// HSM 配置验证
public class HsmComplianceValidator
{
    public async Task<bool> ValidateHsmComplianceAsync(IHsmClient hsmClient)
    {
        var cert = await hsmClient.GetCertificateAsync();

        // 验证 FIPS 140-2 Level 3 认证
        if (!cert.FipsLevel.HasValue || cert.FipsLevel.Value < 3)
            return false;

        // 验证加密算法合规
        foreach (var algo in cert.SupportedAlgorithms)
        {
            if (!FipsComplianceOptions.ApprovedAlgorithms.Contains(algo))
                return false;
        }

        return true;
    }
}
```

#### 8.3.3 密钥托管与恢复

```csharp
// 密钥分片托管（门限签名）
public class ShamirSecretSharing
{
    public const int MinimumShares = 3;
    public const int TotalShares = 5;

    public SecretShare[] Split(byte[] secret, int threshold, int totalShares)
    {
        // 使用 Shamir 门限方案分割密钥
        var random = new SecureRandom();
        var coefficients = new byte[threshold][];

        // 随机生成系数
        for (int i = 1; i < threshold; i++)
        {
            coefficients[i] = new byte[secret.Length];
            random.NextBytes(coefficients[i]);
        }

        // 计算每个分片
        var shares = new SecretShare[totalShares];
        for (int x = 1; x <= totalShares; x++)
        {
            var y = new byte[secret.Length];
            for (int i = 0; i < secret.Length; i++)
            {
                // 多项式求值
                int sum = secret[i];
                for (int j = 1; j < threshold; j++)
                {
                    sum += coefficients[j][i] * Power(x, j);
                }
                y[i] = (byte)sum;
            }
            shares[x - 1] = new SecretShare { X = (byte)x, Y = y };
        }

        return shares;
    }

    public byte[] Reconstruct(SecretShare[] shares)
    {
        // 拉格朗日插值重建密钥
        var secret = new byte[shares[0].Y.Length];
        for (int i = 0; i < secret.Length; i++)
        {
            int result = 0;
            for (int j = 0; j < shares.Length; j++)
            {
                int numerator = 1;
                int denominator = 1;
                for (int k = 0; k < shares.Length; k++)
                {
                    if (j != k)
                    {
                        numerator *= -shares[k].X;
                        denominator *= shares[j].X - shares[k].X;
                    }
                }
                result += shares[j].Y[i] * numerator / denominator;
            }
            secret[i] = (byte)result;
        }
        return secret;
    }
}
```


#### 8.3.4 分级加密方案

```csharp
public enum DataSensitivityLevel
{
    Public,
    Internal,
    Confidential,
    Restricted
}

public class AdaptiveEncryptionService
{
    private readonly IAesService _aes;
    private readonly IKeyVaultService _keyVault;
    private readonly IHsmService _hsm;

    public async Task<byte[]> EncryptAsync(byte[] data, DataSensitivityLevel level, CancellationToken ct)
    {
        return level switch
        {
            DataSensitivityLevel.Restricted => await _hsm.EncryptAsync(data, ct),
            DataSensitivityLevel.Confidential => await _keyVault.EncryptAsync(data, ct),
            DataSensitivityLevel.Internal => _aes.Encrypt(data),
            _ => data
        };
    }
}
```
---

### 8.4 敏感数据脱敏

```csharp
public class DataMaskingService
{
    public static string MaskPhone(string phone)
    {
        if (string.IsNullOrEmpty(phone)) return "";
        return Regex.Replace(phone, @"(\d{3})\d{4}(\d{4})", "$1****$2"); // 138****1234
    }

    public static string MaskEmail(string email)
    {
        if (string.IsNullOrEmpty(email)) return "";
        var parts = email.Split('@');
        if (parts.Length != 2) return email;
        return $"{parts[0][0]}***@{parts[1]}"; // a***@domain.com
    }

    public static string MaskLicenseKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        return $"{key[..4]}****{key[^4..]}"; // ABCD****1234
    }
}

// 日志脱敏
public class SensitiveDataEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var prop in logEvent.Properties)
        {
            if (IsSensitive(prop.Key))
            {
                logEvent.AddProperty(propertyFactory.CreateProperty(
                    prop.Key, MaskValue(prop.Value.ToString(), prop.Key)));
            }
        }
    }
}
```

---

### 8.5 数据备份与恢复

#### 备份策略

```csharp
public class BackupPolicy
{
    // 完整备份：每周日 2:00
    public static readonly CronExpression FullBackup = Cron.Weekly(DayOfWeek.Sunday, 2, 0);
    
    // 增量备份：每天 2:00
    public static readonly CronExpression IncrementalBackup = Cron.Daily(2, 0);
    
    // 事务日志备份：每 15 分钟
    public static readonly CronExpression TransactionLogBackup = Cron.MinuteInterval(15);
    
    // 保留策略
    public static readonly int DailyRetentionDays = 30;
    public static readonly int WeeklyRetentionWeeks = 12;
    public static readonly int MonthlyRetentionMonths = 24;
}
```

#### 安全备份传输

```csharp
public class SecureBackupService
{
    public async Task<BackupResult> PerformBackupAsync(BackupType type)
    {
        var backupFile = GenerateBackupFileName(type);
        
        // 1. 本地生成备份
        await _dbBackupService.ExportAsync(backupFile);
        
        // 2. 加密备份文件
        var encryptedFile = await _encryptionService.EncryptFileAsync(
            backupFile, _backupKey);
        
        // 3. 计算哈希（用于验证完整性）
        var hash = await ComputeFileHashAsync(encryptedFile);
        
        // 4. 传输到安全存储（异地）
        await _secureStorage.UploadAsync(encryptedFile, hash);
        
        // 5. 记录审计
        await _auditRepo.LogAsync("BACKUP_COMPLETED", 
            new { Type = type, File = backupFile, Hash = hash, Size = new FileInfo(encryptedFile).Length });

        return new BackupResult(backupFile, hash, new FileInfo(encryptedFile).Length);
    }
}
```

---

### 8.6 数据库安全

#### SQL 注入防护

```csharp
// 参数化查询（EF Core 默认支持）
var user = await _context.Users
    .FromSqlRaw("SELECT * FROM Users WHERE Id = {0}", userId)  // 参数化
    .FirstOrDefaultAsync();

// 禁止拼接 SQL
// ❌ var sql = $"SELECT * FROM Users WHERE Name = '{name}'";
// ✅ var user = await _context.Users.Where(u => u.Name == name).FirstOrDefaultAsync();

// 严格类型化
public class UserRepository : IUserRepository
{
    public async Task<User?> GetByIdAsync(UserId id)  // 强类型 ID
        => await _db.Users.FindAsync(id);
}
```

#### 最小权限原则

```csharp
// 数据库用户权限配置
public static class DatabasePermissions
{
    // 应用用户：仅 DML 权限
    public const string AppUserPermissions = @"
        GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO AppUser;
        DENY CREATE TABLE TO AppUser;
        DENY DROP TABLE TO AppUser;
    ";

    // 审计用户：仅 SELECT
    public const string AuditUserPermissions = @"
        GRANT SELECT ON SCHEMA::dbo TO AuditUser;
    ";

    // 备份用户：备份权限
    public const string BackupUserPermissions = @"
        GRANT BACKUP DATABASE TO BackupUser;
        GRANT BACKUP LOG TO BackupUser;
    ";
}
```

---

## 9. 业务连续性计划（BCP/DR）

### 9.1 业务连续性指标

金融级系统必须明确定义业务连续性目标：

| 指标 | 定义 | 目标值 | 说明 |
|------|------|--------|------|
| **RTO** (Recovery Time Objective) | 业务中断到恢复的最大可接受时间 | ≤ 30 分钟 | 系统故障后多长时间内恢复服务 |
| **RPO** (Recovery Point Objective) | 数据丢失的最大可接受时间窗口 | ≤ 5 分钟 | 最近多久的数据可以丢失 |
| **MTD** (Maximum Tolerable Downtime) | 业务可承受的最长中断时间 | ≤ 4 小时 | 超过此时间将造成重大业务损失 |
| **CORE** (Critical Operations Recovery Effort) | 核心业务功能恢复所需时间 | ≤ 15 分钟 | 如授权验证、系统锁定等 |

### 9.2 灾难恢复等级

根据 RTO/RPO 划分灾难恢复等级：

| 等级 | RTO | RPO | 适用场景 | 架构要求 |
|------|-----|-----|----------|----------|
| **Tier 0** | 0-1 分钟 | 0 秒 | 实时交易 | 多活架构 |
| **Tier 1** | < 30 分钟 | < 5 分钟 | 核心业务 | 主备自动切换 |
| **Tier 2** | < 4 小时 | < 1 小时 | 一般业务 | 定时备份 + 手动恢复 |
| **Tier 3** | < 24 小时 | < 24 小时 | 非关键业务 | 日备份 + 手动恢复 |

本系统目标：**Tier 1**（RTO ≤ 30 分钟，RPO ≤ 5 分钟）

### 9.3 灾难恢复架构

```
┌─────────────────────────────────────────────────────────────────┐
│                        异地灾备中心                              │
│  ┌─────────────┐    同步/异步复制    ┌─────────────┐             │
│  │  主数据中心  │ ─────────────────▶ │  灾备中心    │             │
│  │  (Primary)  │                    │  (DR Site)  │             │
│  └─────────────┘                    └─────────────┘             │
│         │                                   │                   │
│         │  心跳检测                          │  自动/手动切换     │
│         ▼                                   ▼                   │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                    DNS / Load Balancer                  │    │
│  │            (主站点不可用时自动切换到灾备中心)              │     │
│  └─────────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────────┘
```

#### 数据库灾备配置

```csharp
// SQL Server Always On 可用性组配置
public class DatabaseFailoverOptions
{
    // 同步提交模式（零数据丢失，但增加延迟）
    public bool SynchronousCommit { get; set; } = true;
    
    // 自动故障转移
    public bool AutomaticFailover { get; set; } = true;
    
    // 故障转移阈值（连续失败次数）
    public int FailureConditionLevel { get; set; } = 3;
    
    // 健康检查超时
    public TimeSpan HealthCheckTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
```

#### 数据复制策略

| 数据类型 | 复制模式 | RPO | 说明 |
|----------|----------|-----|------|
| 授权数据 | 同步复制 | 0 秒 | 零丢失 |
| 审计日志 | 异步复制 | < 1 分钟 | 允许少量延迟 |
| 会话数据 | 异步复制 | < 5 分钟 | 可重建 |
| 文件/配置 | 异步复制 | < 5 分钟 | 可重新生成 |

### 9.4 灾难恢复流程

#### 9.4.1 故障检测与评估

```csharp
public class DisasterRecoveryManager
{
    public async Task<DisasterAssessment> AssessDisasterAsync()
    {
        var assessment = new DisasterAssessment();

        // 1. 检查主站点可用性
        assessment.PrimaryAvailable = await CheckPrimarySiteAsync();

        // 2. 检查数据完整性
        assessment.LastReplicationLag = await GetReplicationLagAsync();

        // 3. 评估影响范围
        if (!assessment.PrimaryAvailable)
        {
            assessment.DisasterLevel = await DetermineDisasterLevelAsync();
            assessment.RecommendedAction = assessment.DisasterLevel switch
            {
                DisasterLevel.Critical => RecoveryAction.FailoverToDr,
                DisasterLevel.Severe => RecoveryAction.PrepareFailover,
                _ => RecoveryAction.WaitAndMonitor
            };
        }

        return assessment;
    }

    private async Task<DisasterLevel> DetermineDisasterLevelAsync()
    {
        var dbAvailable = await CheckDatabaseAsync();
        var cacheAvailable = await CheckCacheAsync();
        var licenseAvailable = await CheckLicenseServiceAsync();

        if (!dbAvailable && !cacheAvailable)
            return DisasterLevel.Critical;
        if (!dbAvailable || !licenseAvailable)
            return DisasterLevel.Severe;
        return DisasterLevel.Moderate;
    }
}
```

#### 9.4.2 自动故障切换

```csharp
public class AutomaticFailoverService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var health = await _healthMonitor.GetOverallHealthAsync();

            if (health.Status == HealthStatus.Unhealthy &&
                health.UnhealthyDuration > TimeSpan.FromMinutes(5))
            {
                await TriggerFailoverAsync();
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    public async Task TriggerFailoverAsync()
    {
        _logger.LogCritical("触发自动故障切换");

        // 1. 停止主站点流量
        await _loadBalancer.MarkPrimaryUnhealthyAsync();

        // 2. 提升灾备站点
        await _databaseAG.FailoverAsync();

        // 3. 更新 DNS 记录
        await _dnsService.SwitchToDrSiteAsync();

        // 4. 通知运维团队
        await _notificationService.SendAlertAsync(
            AlertLevel.Critical,
            "系统已自动切换到灾备中心",
            new { FailoverTime = DateTime.UtcNow, Reason = "主站点不可用" }
        );

        // 5. 记录切换审计
        await _auditRepo.LogAsync("DISASTER_FAILOVER", new
        {
            Timestamp = DateTime.UtcNow,
            Source = "Primary",
            Target = "DrSite",
            Trigger = "Automatic"
        });
    }
}
```

#### 9.4.3 手动恢复流程

恢复 Token 由运维在密钥托管系统生成一次性令牌，经双人复核后通过离线渠道分发给值班管理员，使用后立即作废并记录审计。

```csharp
public class DisasterRecoveryProcedure
{
    // 灾难恢复标准操作流程（SOP）
    public static readonly DisasterRecoveryStep[] RecoverySteps = new[]
    {
        new DisasterRecoveryStep
        {
            StepNumber = 1,
            Title = "成立应急小组",
            Description = "通知灾难恢复团队成员，确认各角色职责",
            EstimatedTime = TimeSpan.FromMinutes(5)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 2,
            Title = "评估灾情",
            Description = "确认主站点状态、数据丢失量、业务影响范围",
            EstimatedTime = TimeSpan.FromMinutes(15)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 3,
            Title = "决策是否切换",
            Description = "根据 RTO/RPO 目标决定是否启动灾备切换",
            EstimatedTime = TimeSpan.FromMinutes(10)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 4,
            Title = "执行故障切换",
            Description = "按自动/手动流程切换到灾备中心",
            EstimatedTime = TimeSpan.FromMinutes(30)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 5,
            Title = "验证业务",
            Description = "验证核心业务功能正常，确认数据完整性",
            EstimatedTime = TimeSpan.FromMinutes(20)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 6,
            Title = "通知相关方",
            Description = "通知管理层、客户、合作伙伴",
            EstimatedTime = TimeSpan.FromMinutes(10)
        },
        new DisasterRecoveryStep
        {
            StepNumber = 7,
            Title = "事后复盘",
            Description = "编写事件报告，分析根本原因，改进预案",
            EstimatedTime = TimeSpan.FromDays(1)
        }
    };
}
```

### 9.5 定期演练机制

金融级系统必须定期进行灾难恢复演练：

| 演练类型 | 频率 | 参与人员 | 验证目标 |
|----------|------|----------|----------|
| 桌面演练 | 每季度 | 运维 + 业务 | 流程熟悉度 |
| 功能演练 | 每半年 | 运维 + 开发 | 单点故障恢复 |
| 全链路演练 | 每年 | 全团队 | 完整 RTO/RPO |

```csharp
public class DisasterRecoveryDrill
{
    public async Task<DrillResult> PerformDrillAsync(DrillType type)
    {
        var result = new DrillResult { DrillType = type };

        // 记录演练开始
        await _auditRepo.LogAsync("DR_DRILL_START", new
        {
            Type = type.ToString(),
            Timestamp = DateTime.UtcNow
        });

        try
        {
            switch (type)
            {
                case DrillType.DatabaseFailover:
                    result = await SimulateDatabaseFailoverAsync();
                    break;
                case DrillType.FullSiteFailover:
                    result = await SimulateFullSiteFailoverAsync();
                    break;
                case DrillType.DataRecovery:
                    result = await SimulateDataRecoveryAsync();
                    break;
            }

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            // 记录演练结果
            await _auditRepo.LogAsync("DR_DRILL_COMPLETE", new
            {
                Type = type.ToString(),
                Success = result.Success,
                Duration = result.Duration,
                ErrorMessage = result.ErrorMessage
            });
        }

        return result;
    }
}
```

### 9.6 业务连续性保障措施

| 保障措施 | 实现方式 | 验证方法 |
|----------|----------|----------|
| 多活架构 | 主备自动切换 | 季度演练 |
| 数据冗余 | 同步/异步复制 | 监控复制延迟 |
| 电源冗余 | UPS + 发电机 | 年度测试 |
| 网络冗余 | 多ISP + 专线 | 实时监控 |
| 人员冗余 | A/B 角轮值 | 演练验证 |
| 文档冗余 | 异地存储 | 定期检查 |

---

## 10. 审计日志防篡改机制

金融级系统对审计日志有极高的完整性要求，审计日志本身必须防篡改、防删除、防伪造。

### 10.1 审计日志安全特性

| 特性 | 说明 | 实现方式 |
|------|------|----------|
| **完整性** | 日志一旦写入不可修改、不可删除 | 哈希链 + 数字签名 |
| **不可抵赖** | 操作者无法否认其操作 | 电子签名 + 时间戳 |
| **可追溯** | 可追溯到具体操作人、时间、操作内容 | 完整上下文记录 |
| **防伪造** | 防止恶意伪造审计日志 | 数字签名 + 权限控制 |
| **长期保存** | 合规要求保留至少 5 年 | WORM 存储 |

### 10.2 哈希链实现

哈希链的核心在于将上一条日志的哈希值作为当前日志哈希计算的输入，从而形成链式结构。

```csharp
public class AuditHashCalculator
{
    // 【v3.4 修订】使用静态方法 SHA256.HashData() 替代实例字段，确保线程安全
    // SHA256 实例方法非线程安全，Singleton 并发调用会导致哈希状态损坏

    public string ComputeHash(string entryJson, string previousHash, DateTime timestamp)
    {
        // 核心公式：CurrentHash = SHA256(EntryJson + PreviousHash + Timestamp)
        var dataToHash = $"{entryJson}|{previousHash}|{timestamp.Ticks}";
        // 使用 .NET 5+ 静态方法，线程安全
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dataToHash)));
    }

    public bool VerifyChain(IReadOnlyList<SignedAuditLog> chain, string startPreviousHash)
    {
        var previousHash = startPreviousHash;

        foreach (var item in chain)
        {
            var calculatedHash = ComputeHash(item.Payload, previousHash, item.CreatedAt);
            
            if (item.CurrentHash != calculatedHash)
                return false;

            previousHash = item.CurrentHash;
        }
        return true;
    }
}
```

### 10.3 数字签名服务

数字签名服务负责对审计日志进行签名，确保日志的不可抵赖性。

#### 10.3.1 审计日志实体定义

```csharp
public class SecurityAuditLog
{
    public long Id { get; set; }
    public string TraceId { get; set; }
    public string Action { get; set; }
    public string Payload { get; set; }       // 原始审计数据的 JSON
    public DateTime CreatedAt { get; set; }
    
    // 防篡改字段
    public string CurrentHash { get; set; }   // 当前记录哈希
    public string PreviousHash { get; set; }  // 上一条记录哈希
    public string Signature { get; set; }     // 数字签名
    public string SignerThumbprint { get; set; } // 签名证书指纹
}
```

#### 10.3.2 签名服务实现

`AuditOutboxWorker` 使用 `IAuditSigner` 完成哈希计算与签名：

```csharp
public interface IAuditSigner
{
    SecurityAuditLog Sign(string payload, DateTime createdAt, string previousHash);
    bool Verify(SecurityAuditLog log);
}

public class AuditSigner : IAuditSigner
{
    private readonly RSA _signingKey;
    private readonly X509Certificate2 _certificate;
    private readonly AuditHashCalculator _hashCalculator; // 复用 10.2 的计算器

    public AuditSigner(AuditHashCalculator hashCalculator)
    {
        _hashCalculator = hashCalculator;
        // 从密钥存储区加载签名密钥（HSM 或安全密钥库）
        _signingKey = LoadSigningKey();
        _certificate = LoadSigningCertificate();
    }

    public SecurityAuditLog Sign(string payload, DateTime createdAt, string previousHash)
    {
        // 1. 计算哈希链
        // CurrentHash = SHA256(Payload + PreviousHash + Timestamp)
        var currentHash = _hashCalculator.ComputeHash(payload, previousHash, createdAt);

        // 2. 对关键数据进行签名 (Payload + CurrentHash)
        // 签名包含 CurrentHash 意味着签名也覆盖了 PreviousHash 和 Timestamp，保证了链的完整性
        var dataToSign = $"{payload}|{currentHash}";
        var signatureBytes = _signingKey.SignData(
            Encoding.UTF8.GetBytes(dataToSign),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pss);

        return new SecurityAuditLog
        {
            Payload = payload,
            CreatedAt = createdAt,
            PreviousHash = previousHash,
            CurrentHash = currentHash,
            Signature = Convert.ToBase64String(signatureBytes),
            SignerThumbprint = _certificate.Thumbprint
        };
    }

    public bool Verify(SecurityAuditLog log)
    {
        // 1. 验证哈希一致性
        var calculatedHash = _hashCalculator.ComputeHash(log.Payload, log.PreviousHash, log.CreatedAt);
        if (log.CurrentHash != calculatedHash) return false;

        // 2. 验证数字签名
        var dataToVerify = $"{log.Payload}|{log.CurrentHash}";
        var signatureBytes = Convert.FromBase64String(log.Signature);

        return _signingKey.VerifyData(
            Encoding.UTF8.GetBytes(dataToVerify),
            signatureBytes,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pss);
    }

    // Helper methods (LoadSigningKey, etc.) omitted for brevity
}
```

### 10.4 时间戳服务

```csharp
public class TrustedTimeStampService : ITimeStampService
{
    private readonly HttpClient _rfc3161Client;

    public async Task<TimeStampToken> GetTimeStampTokenAsync(byte[] dataToStamp)
    {
        // RFC 3161 时间戳协议
        var request = CreateTimeStampRequest(dataToStamp);
        var response = await _rfc3161Client.PostAsync(
            _options.TimeStampServerUrl,
            new ByteArrayContent(request));

        return ParseTimeStampResponse(await response.Content.ReadAsByteArrayAsync());
    }

    public async Task<TimeStampToken> GetTrustedTimeStampAsync(AuditLogEntry entry)
    {
        var entryJson = JsonSerializer.Serialize(entry);
        var entryHash = SHA256.HashData(Encoding.UTF8.GetBytes(entryJson));

        return await GetTimeStampTokenAsync(entryHash);
    }
}

public class TimeStampToken
{
    public byte[] Token { get; init; }
    public DateTime Timestamp { get; init; }
    public string TimeStampAuthority { get; init; }
    public byte[] Hash { get; init; }
}
```

### 10.5 追加写入模式（Write-Only）

审计日志必须使用追加写入模式，禁止任何修改和删除操作：

```csharp
public class AppendOnlyAuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _dbContext;
    private readonly IWormStorage _wormStorage;

    public AppendOnlyAuditLogRepository(AppDbContext dbContext, IWormStorage wormStorage)
    {
        _dbContext = dbContext;
        _wormStorage = wormStorage;
    }

    public async Task WriteAsync(SecurityAuditLog log)
    {
        // 追加写入，不允许任何更新或删除
        await _dbContext.SecurityAuditLogs.AddAsync(log);

        // 事务提交后立即同步到只读存储
        await _dbContext.SaveChangesAsync();

        // 异步复制到 WORM 存储
        await _wormStorage.AppendAsync(log);
    }

    // 禁用删除方法
    public Task DeleteAsync(long id) => throw new NotSupportedException(
        "审计日志禁止删除");
    
    // 禁用更新方法
    public Task UpdateAsync(SecurityAuditLog log) => throw new NotSupportedException(
        "审计日志禁止更新");
}
```

### 10.6 WORM 存储（一次写入多次读取）

金融合规要求审计日志在一定期限内不可被修改或删除：

```csharp
public class WormAuditStorage : IWormStorage
{
    private readonly WORMStorageOptions _options;
    // ... BlobServiceClient definitions

    public async Task AppendAsync(SecurityAuditLog log)
    {
        // 写入 WORM 存储（如 AWS S3 Object Lock、Azure Immutable Blob）
        // 路径：audit/yyyy/MM/dd/TraceId.json
        var blobName = $"audit/{log.CreatedAt:yyyy/MM/dd}/{log.TraceId}.json";
        
        await _blobClient.UploadAsync(
            new BinaryData(log), // 序列化整个 SecurityAuditLog 对象
            new BlobUploadOptions
            {
                // 不可变存储配置
                ImmutabilityProperties = new BlobImmutabilityPolicy
                {
                    PolicyMode = BlobImmutabilityPolicyMode.Locked,
                    ExpiresOn = DateTimeOffset.UtcNow.AddYears(7)
                }
            });
    }

    public async Task<bool> VerifyIntegrityAsync(SecurityAuditLog log)
    {
        // 验证 WORM 中存储的副本与数据库一致
        var blobName = $"audit/{log.CreatedAt:yyyy/MM/dd}/{log.TraceId}.json";
        var storedBlob = await _blobClient.GetBlobAsync(blobName);
        var storedLog = storedBlob.Content.ToObject<SecurityAuditLog>();
        
        return storedLog.Signature == log.Signature && 
               storedLog.CurrentHash == log.CurrentHash;
    }
}
```

### 10.7 审计日志完整性验证

```csharp
public class AuditLogIntegrityValidator
{
    private readonly IAuditSigner _signer;
    private readonly IAuditLogRepository _auditRepo;

    public AuditLogIntegrityValidator(IAuditSigner signer, IAuditLogRepository auditRepo)
    {
        _signer = signer;
        _auditRepo = auditRepo;
    }

    public async Task<IntegrityValidationResult> ValidateIntegrityAsync(
        DateTime from, DateTime to)
    {
        var result = new IntegrityValidationResult();
        var entries = await _auditRepo.QueryAsync(from, to);

        var chain = entries.OrderBy(e => e.Id).ToList();

        for (int i = 0; i < chain.Count; i++)
        {
            var entry = chain[i];

            // 1. 验证数字签名（包含哈希一致性检查）
            if (!_signer.Verify(entry))
            {
                result.InvalidEntries.Add(new InvalidEntry
                {
                    EntryId = entry.Id,
                    Reason = "签名验证失败或哈希不匹配"
                });
                continue;
            }

            // 2. 验证哈希链断裂
            // 如果不是第一条，检查 PreviousHash 是否等于上一条的 CurrentHash
            if (i > 0 && entry.PreviousHash != chain[i - 1].CurrentHash)
            {
                result.InvalidEntries.Add(new InvalidEntry
                {
                    EntryId = entry.Id,
                    Reason = $"哈希链断裂: Previous={entry.PreviousHash}, Expected={chain[i - 1].CurrentHash}"
                });
            }
        }

        result.IsValid = !result.InvalidEntries.Any();
        return result;
    }
}
```

### 10.8 审计日志访问控制

```csharp
public class AuditLogAccessControl
{
    // 审计日志访问权限矩阵
    public static readonly Dictionary<string, AuditLogPermission[]> PermissionMatrix = new()
    {
        ["SuperAdmin"] = new[] { AuditLogPermission.Read, AuditLogPermission.Export },
        ["SystemAdmin"] = new[] { AuditLogPermission.Read },
        ["Auditor"] = new[] { AuditLogPermission.Read, AuditLogPermission.Export },
        ["User"] = Array.Empty<AuditLogPermission>()
    };

    public bool CanAccess(string role, AuditLogPermission permission)
    {
        return PermissionMatrix.TryGetValue(role, out var permissions) &&
               permissions.Contains(permission);
    }
}

// 审计日志导出需要额外审批
[SensitiveOperation(VerificationLevel.HardwareKey)]
public record ExportAuditLogsCommand(DateTime From, DateTime To)
    : IRequest<ExportResult>;
```

---

### 10.9 区块链审计锚定

```csharp
public class AuditAnchorService
{
    private readonly IAuditRepository _auditRepo;
    private readonly IAnchorClient _anchor;

    public async Task AnchorDailyBatchAsync(DateTime day, CancellationToken ct)
    {
        var batch = await _auditRepo.GetDailyHashesAsync(day, ct);
        var merkleRoot = MerkleTree.Build(batch).RootHash;
        var anchorId = await _anchor.SubmitAsync(merkleRoot, ct);
        await _auditRepo.SaveAnchorAsync(day, merkleRoot, anchorId, ct);
    }
}
```

### 10.10 服务注册与依赖注入

为了确保审计模块正常工作，必须在 DI 容器中注册相关服务。建议创建扩展方法集中管理：

```csharp
public static class AuditServiceCollectionExtensions
{
    public static IServiceCollection AddAuditServices(this IServiceCollection services, IConfiguration config)
    {
        // 1. 注册核心计算组件
        services.AddSingleton<AuditHashCalculator>();
        services.AddSingleton<IAuditSigner, AuditSigner>();
        
        // 2. 注册存储与队列
        services.AddScoped<IAuditLogRepository, AppendOnlyAuditLogRepository>();
        services.AddSingleton<IWormStorage, WormAuditStorage>();
        services.AddSingleton<IAuditMessagePublisher, AuditMessagePublisher>();
        
        // 【v3.4 新增】注册分布式锁（多实例竞争防护）
        services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        
        // 3. 注册后台 Worker (Hosted Service)
        services.AddHostedService<AuditOutboxWorker>();
        
        // 4. 注册完整性验证服务
        services.AddScoped<AuditLogIntegrityValidator>();

        return services;
    }
}
```

## 11. 监控告警机制


### 11.1 监控体系架构

```
┌─────────────────────────────────────────────────────────────────┐
│                      统一监控平台                                  │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌──────────┐   ┌──────────┐   ┌──────────┐   ┌──────────┐    │
│  │  Prometheus│  │ Grafana  │  │ AlertMgr │  │  日志聚合  │    │
│  │  (指标收集) │  │  (可视化) │  │  (告警)  │  │  (ELK)   │    │
│  └────┬─────┘   └────┬─────┘   └────┬─────┘   └────┬─────┘    │
│       │              │              │              │           │
│       └──────────────┴──────────────┴──────────────┘           │
│                           │                                     │
│                           ▼                                     │
│  ┌─────────────────────────────────────────────────────────────┐│
│  │                    数据采集层                                 ││
│  │  ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─  ││
│  │  • 应用指标（请求延迟、吞吐量、错误率）                        ││
│  │  • 业务指标（授权验证次数、系统锁定次数）                      ││
│  │  • 系统指标（CPU、内存、磁盘、网络）                          ││
│  │  • 安全指标（认证失败次数、异常访问）                         ││
│  └─────────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────────┘
```

### 11.2 核心监控指标

#### 11.2.1 业务指标

```csharp
public class BusinessMetrics
{
    // 业务操作计数器
    private readonly Counter<long> _licenseValidationsTotal = Metrics
        .CreateCounter("insight_license_validations_total",
            "授权验证总次数",
            new CounterConfiguration { LabelNames = new[] { "result" } });

    private readonly Counter<long> _systemLocksTotal = Metrics
        .CreateCounter("insight_system_locks_total",
            "系统锁定总次数",
            new CounterConfiguration { LabelNames = new[] { "reason" } });

    private readonly Counter<long> _auditLogsWrittenTotal = Metrics
        .CreateCounter("insight_audit_logs_written_total",
            "审计日志写入总次数");

    // 业务操作延迟直方图
    private readonly Histogram _licenseValidationDuration = Metrics
        .CreateHistogram("insight_license_validation_duration_seconds",
            "授权验证耗时",
            new HistogramConfiguration
            {
                Buckets = Histogram.ExponentialBuckets(0.001, 2, 12)
            });

    // 实时 gauge
    private readonly Gauge _currentSecurityLevel = Metrics
        .CreateGauge("insight_current_security_level",
            "当前安全等级（0=Normal, 1=Elevated, 2=Degraded, 3=Locked, 4=Recovery, 5=Emergency）");

    private readonly Gauge _activeUsers = Metrics
        .CreateGauge("insight_active_users",
            "当前活跃用户数");
}
```

#### 11.2.2 安全监控指标

```csharp
public class SecurityMetrics
{
    // 认证失败计数
    private readonly Counter<long> _authFailuresTotal = Metrics
        .CreateCounter("insight_auth_failures_total",
            "认证失败总次数",
            new CounterConfiguration { LabelNames = new[] { "failure_type" } });

    // 授权拒绝计数
    private readonly Counter<long> _authorizationDenialsTotal = Metrics
        .CreateCounter("insight_authorization_denials_total",
            "授权拒绝总次数",
            new CounterConfiguration { LabelNames = new[] { "permission" } });

    // 异常操作告警
    private readonly Counter<long> _suspiciousOperationsTotal = Metrics
        .CreateCounter("insight_suspicious_operations_total",
            "可疑操作总次数",
            new CounterConfiguration { LabelNames = new[] { "operation_type" } });

    // 硬件变更检测
    private readonly Counter<long> _hardwareChangesTotal = Metrics
        .CreateCounter("insight_hardware_changes_total",
            "硬件变更总次数",
            new CounterConfiguration { LabelNames = new[] { "change_type" } });

    // 限流触发计数
    private readonly Counter<long> _rateLimitTriggersTotal = Metrics
        .CreateCounter("insight_rate_limit_triggers_total",
            "限流触发总次数",
            new CounterConfiguration { LabelNames = new[] { "user_id" } });
}
```

### 11.3 告警规则定义

#### 11.3.1 告警级别

| 级别 | 名称 | 说明 | 响应时间 | 通知方式 |
|------|------|------|----------|----------|
| **P1** | 紧急 | 核心服务不可用、数据泄露风险 | < 5 分钟 | 电话 + 短信 + 邮件 |
| **P2** | 高 | 主要功能受损、性能严重下降 | < 15 分钟 | 短信 + 邮件 |
| **P3** | 中 | 次要功能异常、指标异常 | < 1 小时 | 邮件 |
| **P4** | 低 | 预警信息、优化建议 | < 24 小时 | 邮件 |

#### 11.3.2 告警规则配置

```yaml
# alert-rules.yml
groups:
  - name: insight-critical
    interval: 30s
    rules:
      # P1: 系统不可用
      - alert: SystemDown
        expr: up{job="insight"} == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "系统不可用"
          description: "系统已停止响应超过 1 分钟"

      # P1: 数据泄露风险
      - alert: MultipleAuthFailures
        expr: rate(insight_auth_failures_total[5m]) > 10
        for: 2m
        labels:
          severity: critical
        annotations:
          summary: "认证失败率异常"
          description: "5分钟内认证失败超过10次，可能存在暴力破解"

      # P1: 硬件篡改检测
      - alert: HardwareTamperingDetected
        expr: insight_hardware_changes_total{change_type="critical"} > 0
        for: 0m
        labels:
          severity: critical
        annotations:
          summary: "检测到硬件篡改"
          description: "关键硬件组件发生变更"

      # P2: 系统降级
      - alert: SecurityLevelElevated
        expr: insight_current_security_level >= 2
        for: 1m
        labels:
          severity: high
        annotations:
          summary: "系统安全等级提升"
          description: "系统已进入降级或更高安全等级（Degraded/Locked/Recovery/Emergency）"

      # P2: 性能严重下降
      - alert: HighLatency
        expr: histogram_quantile(0.95, rate(insight_request_duration_seconds_bucket[5m])) > 2
        for: 5m
        labels:
          severity: high
        annotations:
          summary: "API 响应延迟过高"
          description: "95% 分位延迟超过 2 秒"

      # P2: 授权服务异常
      - alert: LicenseServiceDegraded
        expr: rate(insight_license_validations_total{result="error"}[5m]) > 0.1
        for: 3m
        labels:
          severity: high
        annotations:
          summary: "授权服务降级"
          description: "授权验证失败率超过 10%"
```

#### 11.3.3 消息队列监控告警

```yaml
# RabbitMQ 监控告警规则
groups:
  - name: rabbitmq
    interval: 30s
    rules:
      # P1: 队列积压告警
      - alert: AuditQueueBacklog
        expr: rabbitmq_queue_messages_ready{queue="audit.queue"} > 10000
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "审计队列积压"
          description: "审计队列积压超过 10000 条消息"

      # P1: 死信队列积压告警
      - alert: DeadLetterQueueBacklog
        expr: rabbitmq_queue_messages_ready{queue="audit.dlq"} > 100
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "死信队列积压"
          description: "死信队列积压超过 100 条，需要人工处理"

      # P2: 消费者存活告警
      - alert: ConsumerDown
        expr: rabbitmq_queue_consumers{queue="audit.queue"} == 0
        for: 1m
        labels:
          severity: high
        annotations:
          summary: "审计队列消费者离线"
          description: "审计队列消费者离线，消息将堆积"

      # P2: 消息发布速率告警
      - alert: MessagePublishRateHigh
        expr: rate(rabbitmq_channel_messages_published_total[5m]) > 5000
        for: 2m
        labels:
          severity: high
        annotations:
          summary: "消息发布速率异常"
          description: "消息发布速率超过 5000/秒"

      # P3: 连接数告警
      - alert: ConnectionCountHigh
        expr: rabbitmq_connections > 1000
        for: 5m
        labels:
          severity: medium
        annotations:
          summary: "RabbitMQ 连接数过高"
          description: "当前连接数 {0}，接近上限"
```

```csharp
// RabbitMQ 健康检查
public class RabbitMQHealthCheck : IHealthCheck
{
    private readonly IConnection _connection;
    
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken ct)
    {
        if (!_connection.IsOpen)
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ 连接断开"));
            
        var queueInfo = GetQueueMetrics("audit.queue");
        
        if (queueInfo.MessagesReady > 10000)
            return Task.FromResult(HealthCheckResult.Degraded(
                $"审计队列积压: {queueInfo.MessagesReady}"));
                
        return Task.FromResult(HealthCheckResult.Healthy());
    }
}
```

### 11.4 告警通知渠道

```csharp
public interface IAlertNotificationService
{
    Task SendAlertAsync(Alert alert);
}

public class AlertNotificationService : IAlertNotificationService
{
    private readonly IEnumerable<INotificationChannel> _channels;

    public async Task SendAlertAsync(Alert alert)
    {
        // 根据告警级别选择通知渠道
        var channels = GetChannelsForLevel(alert.Level);

        foreach (var channel in channels)
        {
            try
            {
                await channel.SendAsync(alert);
            }
            catch (Exception ex)
            {
                // 记录发送失败，但继续尝试其他渠道
                _logger.LogWarning(ex, "告警发送失败: {Channel}", channel.Name);
            }
        }

        // 记录审计日志
        await _auditRepo.LogAsync("ALERT_SENT", new
        {
            AlertId = alert.Id,
            Level = alert.Level.ToString(),
            Title = alert.Title,
            Channels = channels.Select(c => c.Name).ToArray()
        });
    }

    private IEnumerable<INotificationChannel> GetChannelsForLevel(AlertLevel level)
    {
        return level switch
        {
            AlertLevel.P1 => new INotificationChannel[]
            {
                _smsChannel, _phoneChannel, _emailChannel, _webhookChannel
            },
            AlertLevel.P2 => new INotificationChannel[]
            {
                _smsChannel, _emailChannel
            },
            _ => new INotificationChannel[] { _emailChannel }
        };
    }
}
```

### 11.5 告警收敛与抑制

```csharp
public class AlertAggregator
{
    // 相同根因的告警在时间窗口内合并
    public async Task<AggregatedAlert> AggregateAsync(IEnumerable<Alert> alerts, TimeSpan window)
    {
        var grouped = alerts
            .GroupBy(a => a.Fingerprint)  // 相同指纹的告警聚合
            .Select(g => new AggregatedAlert
            {
                Fingerprint = g.Key,
                Count = g.Count(),
                FirstOccurrence = g.Min(a => a.StartedAt),
                LastOccurrence = g.Max(a => a.FiredAt),
                Severity = g.Max(a => a.Level),
                Summary = g.First().Annotations.Summary,
                Description = g.First().Annotations.Description,
                Instances = g.Select(a => a.Instance).Distinct().ToList()
            });

        return await Task.FromResult(grouped.FirstOrDefault());
    }
}

// 告警抑制规则
public class AlertSuppressionRules
{
    public bool ShouldSuppress(Alert newAlert, IEnumerable<Alert> activeAlerts)
    {
        // P1 告警不被抑制
        if (newAlert.Level == AlertLevel.P1) return false;

        // 如果已有 P1 告警，抑制低级别告警
        var criticalActive = activeAlerts.Any(a => a.Level == AlertLevel.P1);
        if (criticalActive && newAlert.Level > AlertLevel.P1)
            return true;

        // 相同根因的告警在冷却期内抑制
        var similar = activeAlerts.FirstOrDefault(a =>
            a.Fingerprint == newAlert.Fingerprint &&
            (DateTime.UtcNow - a.FiredAt).TotalMinutes < 10);
        
        return similar != null;
    }
}
```

### 11.6 监控仪表盘

```csharp
// Grafana Dashboard JSON 配置
public static class GrafanaDashboards
{
    public static readonly Dashboard InsightOverview = new()
    {
        Title = "Insight 系统总览",
        Tags = new[] { "insight", "overview" },
        Panels = new[]
        {
            new Panel
            {
                Title = "系统健康状态",
                Type = "stat",
                Targets = new[]
                {
                    new Target { Expr = "insight_current_security_level" }
                }
            },
            new Panel
            {
                Title = "API 请求延迟 (P95)",
                Type = "graph",
                Targets = new[]
                {
                    new Target { Expr = "histogram_quantile(0.95, rate(insight_request_duration_seconds_bucket[5m]))" }
                }
            },
            new Panel
            {
                Title = "授权验证趋势",
                Type = "graph",
                Targets = new[]
                {
                    new Target { Expr = "rate(insight_license_validations_total[5m])", LegendFormat = "{{result}}" }
                }
            },
            new Panel
            {
                Title = "认证失败率",
                Type = "graph",
                Targets = new[]
                {
                    new Target { Expr = "rate(insight_auth_failures_total[5m])", LegendFormat = "{{failure_type}}" }
                }
            },
            new Panel
            {
                Title = "数据库连接池使用率",
                Type = "gauge",
                Targets = new[]
                {
                    new Target { Expr = "sqlserver_pool_used / sqlserver_pool_size * 100" }
                }
            }
        }
    };
}
```

---

### 11.7 智能告警降噪

通过去重、抑制与合并，降低误报与重复告警。

```yaml
route:
  group_by: ["alertname", "service", "instance"]
  group_wait: 30s
  group_interval: 5m
  repeat_interval: 2h

inhibit_rules:
  - source_match:
      severity: "critical"
    target_match:
      severity: "warning"
    equal: ["service", "instance"]

mute_time_intervals:
  - name: "maintenance"
    time_intervals:
      - weekdays: ["saturday", "sunday"]
        times:
          - start_time: "00:00"
            end_time: "23:59"
```

### 11.8 SLO 与告警闭环

| 维度 | SLO 目标 | 监控窗口 | 告警条件 |
|------|---------|----------|----------|
| 可用性 | 99.9% | 30 天 | 可用性低于 99.9% |
| 延迟 | P95 < 800ms | 7 天 | P95 超过 1s |
| 错误率 | < 0.5% | 24 小时 | 错误率超过 1% |
| 关键任务成功率 | > 99.5% | 24 小时 | 成功率低于 99% |

告警闭环流程：

1. 告警触发并自动归类到对应 SLO
2. 责任人确认并建立处理记录
3. 处置完成后补充根因与恢复时间
4. 复盘结论同步到监控指标与阈值
5. 持续验证改进效果并回填指标

## 12. 合规要求


金融级系统必须满足行业合规要求，本章节梳理主要合规标准与系统对应措施。

### 12.1 中国网络安全等级保护 2.0（等保 2.0）

#### 12.1.1 安全防护架构

```
┌─────────────────────────────────────────────────────────────────┐
│                    等保 2.0 安全架构                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  安全通信网络 ─────────────────────────────────────────────────│
│  ├─ 网络架构      ┌─────────────┐                                │
│  ├─ 通信传输      │  加密传输   │  TLS 1.3 + 国密算法            │
│  └─ 访问控制      │  API 鉴权   │  JWT + RBAC                    │
│                  └─────────────┘                                │
│                                                                 │
│  安全区域边界 ─────────────────────────────────────────────────│
│  ├─ 边界防护      │  防火墙    │  WAF + API Gateway             │
│  ├─ 入侵防范      │  IDS/IPS  │  异常检测                      │
│  └─ 审计控制      │  日志审计  │  集中日志 + 防篡改             │
│                                                                 │
│  安全计算环境 ─────────────────────────────────────────────────│
│  ├─ 身份鉴别      │  多因素    │  密码 + OTP + 硬件             │
│  ├─ 访问控制      │  最小权限  │  声明式权限                    │
│  ├─ 审计安全      │  审计日志  │  防篡改 + 不可抵赖            │
│  └─ 入侵防范      │  完整性    │  文件哈希 + 运行时检测         │
│                                                                 │
│  安全管理中心 ─────────────────────────────────────────────────│
│  ├─ 系统管理      │  配置管理  │  配置基线                      │
│  ├─ 审计管理      │  日志分析  │  SIEM 集成                     │
│  └─ 安全管理      │  风险评估  │  定期渗透测试                   │
│                                                                 │
│  安全管理制度 ─────────────────────────────────────────────────│
│  ├─ 安全策略      │  安全基线  │  安全策略文档                  │
│  ├─ 安全管理      │  运维流程  │  变更/发布/应急流程            │
│  └─ 安全机构      │  职责分工  │  安全团队架构                  │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

#### 12.1.2 等保级别要求映射

| 等保要求 | 本系统实现 | 验证方法 |
|----------|------------|----------|
| **身份鉴别** | 多因素认证 (MFA) | 测试登录流程 |
| **访问控制** | RBAC + 声明式权限 | 权限矩阵测试 |
| **审计日志** | 防篡改审计 + 数字签名 | 日志完整性验证 |
| **数据传输** | TLS 1.3 加密 | 流量抓包分析 |
| **数据存储** | AES-256 加密 | 加密算法检测 |
| **密钥管理** | HSM + 分层密钥 | 密钥管理审计 |
| **入侵检测** | 完整性检测 + 运行时监控 | 渗透测试 |
| **容灾备份** | RPO ≤ 5min, RTO ≤ 30min | 演练验证 |

### 12.2 SOC 2 Type II

#### 12.2.1 五大赛信原则

| 原则 | 说明 | 系统对应措施 |
|------|------|--------------|
| **安全性 (Security)** | 系统抵御未授权访问的能力 | 认证、授权、审计、加密 |
| **可用性 (Availability)** | 系统满足可用性承诺的能力 | 健康检查、故障切换、监控 |
| **处理完整性 (Processing Integrity)** | 系统处理完整准确的性能 | 事务机制、数据校验、审计 |
| **保密性 (Confidentiality)** | 保护机密信息 | 加密、访问控制、脱敏 |
| **隐私性 (Privacy)** | 保护个人信息 | 隐私政策、数据脱敏、同意管理 |

#### 12.2.2 SOC 2 审计控制点

```csharp
// SOC 2 审计证据收集
public class Soc2AuditEvidenceCollector
{
    public async Task<AuditEvidencePackage> CollectEvidenceAsync()
    {
        var evidence = new AuditEvidencePackage
        {
            CollectedAt = DateTime.UtcNow,
            Period = GetCurrentAuditPeriod()
        };

        // CC1: 控制环境
        evidence.SecurityPolicy = await _policyRepo.GetCurrentAsync("security");
        evidence.OrgChart = await _orgRepo.GetSecurityTeamAsync();

        // CC2: 沟通与信息
        evidence.SecurityAwarenessRecords = await _trainingRepo.GetRecordsAsync();

        // CC3: 风险评估
        evidence.RiskAssessment = await _riskService.GetLatestAssessmentAsync();

        // CC5: 控制活动
        evidence.ChangeManagementLogs = await _gitRepo.GetChangesAsync();
        evidence.AccessReviewLogs = await _accessRepo.GetReviewLogsAsync();

        // CC6: 监控活动
        evidence.IncidentLogs = await _incidentRepo.GetAllAsync();
        evidence.PenetrationTestReports = await _securityRepo.GetReportsAsync();

        // CC7: 风险缓解
        evidence.VulnerabilityRemediation = await _vulnRepo.GetRemediationAsync();

        return evidence;
    }
}
```

### 12.3 PCI DSS（支付卡行业数据安全标准）

若系统涉及支付卡处理：

```csharp
public class PciDssComplianceOptions
{
    // PCI DSS 要求
    public const string Requirement_1_1 = "安装并维护防火墙配置";
    public const string Requirement_2_1 = "更改供应商默认值";
    public const string Requirement_3_1 = "保护存储的持卡人数据";
    public const string Requirement_3_2 = "保护传输中的持卡人数据";
    public const string Requirement_7_1 = "按业务需要限制持卡人数据访问";
    public const string Requirement_8_2 = "管理所有用户身份验证";
    public const string Requirement_10_1 = "实施审计追踪";
    public const string Requirement_11_1 = "定期测试安全系统";

    // 本系统不存储卡号，但需确保通信安全
    public bool RequiresPciCompliance => false; // 根据业务判断
}

// 持卡人数据处理规范
public class CardholderDataHandler
{
    // 禁止在日志中记录敏感信息
    public void LogTransaction(Transaction tx)
    {
        // ❌ 禁止：记录完整卡号
        // _logger.LogInformation("卡号: {CardNumber}", tx.CardNumber);

        // ✅ 正确：只记录脱敏信息
        _logger.LogInformation("卡号后四位: {LastFour}", tx.CardNumber[^4..]);
        
        // ✅ 正确：记录脱敏的授权码
        _logger.LogInformation("授权码: {AuthCode}", MaskAuthCode(tx.AuthCode));
    }
}
```

---

### 12.4 GDPR（通用数据保护条例）

| GDPR 要求 | 系统措施 | 验证方法 |
|----------|----------|----------|
| 数据最小化 | 字段白名单 + 分级加密 | 字段审计 |
| 数据可携带 | 导出接口 + 审计记录 | 导出流程测试 |
| 被遗忘权 | 数据删除与匿名化 | 删除工单复核 |
| 同意管理 | 明确授权记录 + 可撤销 | 合规审计 |
| 跨境传输 | 区域隔离 + 加密传输 | 访问路径审查 |

### 12.5 数据出境安全评估（适用跨境金融）

```csharp
public class DataCrossBorderCompliance
{
    // 数据分级
    public enum DataCategory
    {
        Public,        // 公开数据
        Internal,      // 内部数据
        Personal,      // 个人信息
        Sensitive,     // 敏感个人信息
        Core,          // 核心数据（重要数据）
    }

    // 数据出境合规检查
    public async Task<ComplianceResult> CheckDataExportAsync(DataExportRequest request)
    {
        var result = new ComplianceResult();

        // 1. 数据分类分级
        var category = ClassifyData(request.DataFields);
        result.DataCategory = category;

        // 2. 出境必要性评估
        if (category >= DataCategory.Sensitive)
        {
            result.NecessityAssessment = await AssessNecessityAsync(request);
        }

        // 3. 保护能力评估
        result.ProtectionCapability = await AssessProtectionAsync(request.Destination);

        // 4. 安全评估申报（核心/敏感数据需申报）
        if (category >= DataCategory.Sensitive && !result.IsExempt)
        {
            result.RequiresSecurityAssessment = true;
            result.AssessmentAuthority = "国家网信办";
        }

        return result;
    }

    // 出境数据最小化原则
    public static readonly string[] AllowedExportFields = new[]
    {
        "user_id", "transaction_id", "timestamp", "amount", "currency"
    };

    public static readonly string[] ProhibitedExportFields = new[]
    {
        "password", "biometric_data", "card_number", "cvv"
    };
}
```

### 12.6 合规检查清单

```csharp
public class ComplianceChecklist
{
    public static readonly ComplianceItem[] Items = new[]
    {
        // 身份与访问管理
        new ComplianceItem { Id = "IAM-01", Category = "身份鉴别", Requirement = "多因素认证", Status = "Implemented" },
        new ComplianceItem { Id = "IAM-02", Category = "身份鉴别", Requirement = "密码复杂度策略", Status = "Implemented" },
        new ComplianceItem { Id = "IAM-03", Category = "访问控制", Requirement = "最小权限原则", Status = "Implemented" },
        new ComplianceItem { Id = "IAM-04", Category = "访问控制", Requirement = "定期访问审查", Status = "Implemented" },

        // 审计与监控
        new ComplianceItem { Id = "AUD-01", Category = "审计日志", Requirement = "全量操作审计", Status = "Implemented" },
        new ComplianceItem { Id = "AUD-02", Category = "审计日志", Requirement = "日志防篡改", Status = "Implemented" },
        new ComplianceItem { Id = "AUD-03", Category = "审计日志", Requirement = "日志保留 ≥ 5年", Status = "Implemented" },
        new ComplianceItem { Id = "MON-01", Category = "安全监控", Requirement = "7×24 监控", Status = "Implemented" },
        new ComplianceItem { Id = "MON-02", Category = "安全监控", Requirement = "事件响应流程", Status = "Implemented" },

        // 数据安全
        new ComplianceItem { Id = "DATA-01", Category = "数据加密", Requirement = "传输加密 (TLS 1.3)", Status = "Implemented" },
        new ComplianceItem { Id = "DATA-02", Category = "数据加密", Requirement = "存储加密 (AES-256)", Status = "Implemented" },
        new ComplianceItem { Id = "DATA-03", Category = "密钥管理", Requirement = "HSM 密钥保护", Status = "Implemented" },
        new ComplianceItem { Id = "DATA-04", Category = "密钥管理", Requirement = "密钥轮换策略", Status = "Implemented" },

        // 业务连续性
        new ComplianceItem { Id = "BCP-01", Category = "容灾备份", Requirement = "RTO ≤ 30分钟", Status = "Implemented" },
        new ComplianceItem { Id = "BCP-02", Category = "容灾备份", Requirement = "RPO ≤ 5分钟", Status = "Implemented" },
        new ComplianceItem { Id = "BCP-03", Category = "容灾备份", Requirement = "年度灾备演练", Status = "Implemented" },

        // 变更管理
        new ComplianceItem { Id = "CHG-01", Category = "变更管理", Requirement = "变更审批流程", Status = "Implemented" },
        new ComplianceItem { Id = "CHG-02", Category = "变更管理", Requirement = "变更审计记录", Status = "Implemented" },
    };
}
```

### 12.7 定期合规评估

```csharp
public class ComplianceAssessmentScheduler
{
    // 合规评估计划
    public static readonly ComplianceAssessmentPlan Plan = new()
    {
        Assessments = new[]
        {
            new ScheduledAssessment
            {
                Name = "等保测评",
                Frequency = Frequency.Annually,
                NextDue = DateTime.Parse("2026-06-01"),
                Responsible = "安全团队"
            },
            new ScheduledAssessment
            {
                Name = "SOC 2 Type II 审计",
                Frequency = Frequency.Annually,
                NextDue = DateTime.Parse("2026-09-01"),
                Responsible = "合规团队"
            },
            new ScheduledAssessment
            {
                Name = "渗透测试",
                Frequency = Frequency.Quarterly,
                NextDue = DateTime.Parse("2026-04-01"),
                Responsible = "安全团队"
            },
            new ScheduledAssessment
            {
                Name = "漏洞扫描",
                Frequency = Frequency.Monthly,
                NextDue = DateTime.Parse("2026-03-01"),
                Responsible = "运维团队"
            },
            new ScheduledAssessment
            {
                Name = "访问权限审查",
                Frequency = Frequency.Quarterly,
                NextDue = DateTime.Parse("2026-04-01"),
                Responsible = "IT 管理"
            },
            new ScheduledAssessment
            {
                Name = "密码策略审查",
                Frequency = Frequency.Quarterly,
                NextDue = DateTime.Parse("2026-04-01"),
                Responsible = "IT 管理"
            }
        }
    };
}
```

---

## 13. 测试策略

### 13.1 测试金字塔

金融级系统必须建立完整的测试体系，确保实现质量：

```
                    ▲
                   /E2E (端到端测试)
                  /─────────────
                 /  集成测试
                /─────────────
               /   单元测试
              /─────────────
             ▼
```

| 层级 | 占比 | 目标 | 工具 |
|------|------|------|------|
| 单元测试 | 70% | 验证单个类/方法逻辑正确性 | xUnit + FluentAssertions |
| 集成测试 | 20% | 验证组件间交互正确性 | xUnit + Testcontainers |
| E2E测试 | 10% | 验证完整业务流程 | Playwright / Cypress |

### 13.2 单元测试规范

#### 13.2.1 测试覆盖要求

```csharp
// 代码覆盖率要求
public class TestCoverageRequirements
{
    // 业务逻辑层（BLL）覆盖率 ≥ 80%
    public const int BusinessLayerMinCoverage = 80;
    
    // 数据访问层（DAL）覆盖率 ≥ 70%
    public const int DataAccessLayerMinCoverage = 70;
    
    // 管道行为（Behaviors）覆盖率 ≥ 90%
    public const int PipelineBehaviorMinCoverage = 90;
    
    // 关键安全组件覆盖率 = 100%
    public const int SecurityComponentsMinCoverage = 100;
}
```

#### 13.2.2 测试命名规范

```csharp
// [方法]_[场景]_[预期结果]
public class LockSystemCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidRequest_ShouldCreateLockRecord()
    {
        // Arrange
        var command = new LockSystemCommand("测试锁定", "user123");
        
        // Act
        var result = await _handler.Handle(command, CancellationToken.None);
        
        // Assert
        result.Should().NotBeNull();
        result.LockRecordId.Should().NotBeEmpty();
    }
    
    [Fact]
    public async Task Handle_ExpiredLicense_ShouldThrowException()
    {
        // Arrange
        _licenseService.Setup(x => x.GetStatusAsync())
            .ReturnsAsync(new LicenseStatus { IsExpired = true });
            
        var command = new LockSystemCommand("测试", "user123");
        
        // Act & Assert
        await Assert.ThrowsAsync<LicenseExpiredException>(() => 
            _handler.Handle(command, CancellationToken.None));
    }
}
```

#### 13.2.3 MediatR Pipeline 测试

```csharp
public class PipelineBehaviorTests
{
    [Fact]
    public async Task AuthenticationBehavior_ValidToken_ShouldPass()
    {
        // Arrange
        var request = new TestRequest();
        var token = GenerateValidJwtToken();
        
        var behavior = new AuthenticationBehavior<TestRequest, TestResponse>(
            _tokenService.Object, _httpContextAccessor);
            
        _httpContextAccessor.Setup(x => x.HttpContext.Request.Headers["Authorization"])
            .Returns($"Bearer {token}");
            
        // Act & Assert
        var response = await behavior.Handle(request, Next, CancellationToken.None);
        NextWasCalled.Should().BeTrue();
    }
    
    [Fact]
    public async Task AuthenticationBehavior_NoToken_ShouldThrow401()
    {
        // Arrange
        var request = new TestRequest();
        var behavior = new AuthenticationBehavior<TestRequest, TestResponse>(
            _tokenService.Object, _httpContextAccessor);
            
        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(() => 
            behavior.Handle(request, Next, CancellationToken.None));
    }
}
```

### 13.3 集成测试规范

#### 13.3.1 测试数据库

```csharp
// 使用 Testcontainers 进行隔离测试
public class DatabaseIntegrationTests : IClassFixture<DatabaseContainerFixture>
{
    private readonly AppDbContext _context;
    
    public DatabaseIntegrationTests(DatabaseContainerFixture fixture)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(fixture.ConnectionString)
            .Options;
            
        _context = new AppDbContext(options);
    }
    
    [Fact]
    public async Task LicenseRepository_GetActive_ShouldReturnValidLicense()
    {
        // Arrange
        var license = new SystemLicense 
        { 
            IsActive = true, 
            ExpiresAt = DateTime.UtcNow.AddDays(30) 
        };
        await _context.Licenses.AddAsync(license);
        await _context.SaveChangesAsync();
        
        // Act
        var result = await _licenseRepo.GetActiveAsync();
        
        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(license.Id);
    }
}
```

#### 13.3.2 API 集成测试

```csharp
public class ApiIntegrationTests : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _client;
    
    [Fact]
    public async Task LockSystem_AuthorizedUser_ShouldReturn200()
    {
        // Arrange
        var token = GenerateAdminToken();
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", token);
            
        var request = new { Reason = "测试锁定" };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/system/lock", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
    
    [Fact]
    public async Task LockSystem_NoAuth_ShouldReturn401()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/system/lock", 
            new { Reason = "测试" });
            
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

### 13.4 E2E 测试规范

#### 13.4.1 关键业务流程测试

```csharp
// Playwright E2E 测试示例
public class BusinessFlowTests
{
    [Fact]
    public async Task Admin_LockAndRecoverSystem_FullFlow()
    {
        // 1. 登录管理员账号
        await Page.GotoAsync("/login");
        await Page.FillAsync("#username", "admin");
        await Page.FillAsync("#password", "admin123");
        await Page.ClickAsync("#login");
        
        // 2. 锁定系统
        await Page.GotoAsync("/admin/system");
        await Page.ClickAsync("#lock-system");
        await Page.FillAsync("#reason", "测试锁定");
        await Page.ClickAsync("#confirm");
        
        // 3. 验证系统已锁定
        var status = await Page.TextContentAsync("#system-status");
        status.Should().Contain("Locked");
        
        // 4. 恢复系统
        await Page.ClickAsync("#recover-system");
        await Page.FillAsync("#token", "recovery-token");
        await Page.ClickAsync("#confirm");
        
        // 5. 验证系统已恢复
        status = await Page.TextContentAsync("#system-status");
        status.Should().Contain("Normal");
    }
}
```

### 13.5 测试基础设施

#### 13.5.1 CI/CD 集成

```yaml
# azure-pipelines.yml
stages:
  - stage: Test
    jobs:
      - job: UnitTests
        steps:
          - script: dotnet test --configuration Release --collect:"XPlat Code Coverage"
            displayName: Run Unit Tests
            
          - task: PublishCodeCoverageResults@1
            inputs:
              codeCoverageTool: 'Cobertura'
              summaryFileLocation: '$(Agent.TempDirectory)/**/coverage.cobertura.xml'
              
      - job: IntegrationTests
        steps:
          - script: docker-compose up -d
            displayName: Start Test Containers
            
          - script: dotnet test --configuration Release --filter "Category=Integration"
            displayName: Run Integration Tests
            
  - stage: QualityGate
    jobs:
      - job: CoverageCheck
        steps:
          - script: |
              COVERAGE=$(cat coverage_summary.json | jq -r '.linecoverage')
              if (( $(echo "$COVERAGE < 80" | bc -l) )); then
                echo "Coverage $COVERAGE% is below 80%"
                exit 1
              fi
            displayName: Check Coverage Threshold
```

#### 13.5.2 测试数据管理

```csharp
// 测试数据生成器
public class TestDataGenerator
{
    public static SystemLicense GenerateValidLicense()
    {
        return new SystemLicense
        {
            Id = Guid.NewGuid(),
            LicenseKey = "TEST-" + Guid.NewGuid().ToString("N"),
            HardwareId = "HW-TEST-001",
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            SecurityLevel = SecurityLevel.Normal,
            CreatedAt = DateTime.UtcNow
        };
    }
    
    public static User GenerateAdminUser()
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Username = "test-admin",
            Role = "SystemAdmin",
            Permissions = new[] { "system.lock", "system.recover", "audit.view" },
            IsActive = true
        };
    }
}
```

---

### 13.6 契约测试

服务接口必须与契约一致，避免兼容性破坏。

```csharp
public class ApiContractTests
{
    [Fact]
    public async Task GetSystemStatus_ResponseShouldMatchContract()
    {
        var response = await _client.GetAsync("/api/v1/system/status");
        var content = await response.Content.ReadAsStringAsync();
        ContractValidator.Validate("contracts/system-status.json", content);
    }
}
```

---

### 13.7 混沌工程

通过故障注入验证系统韧性与降级策略。

| 场景 | 注入方式 | 期望结果 |
|------|----------|----------|
| Redis 不可用 | 断开连接 | 自动降级到 MemoryCache |
| 授权服务超时 | 延迟 10s | 触发熔断与降级 |
| 数据库抖动 | 随机超时 | 事务回滚，告警触发 |
| 节点重启 | 容器重启 | 自动恢复且无数据丢失 |

```csharp
public class ChaosExperiment
{
    public string Name { get; init; } = "";
    public string Target { get; init; } = "";
    public TimeSpan Duration { get; init; }
}

public class ChaosPlan
{
    public IReadOnlyList<ChaosExperiment> Experiments { get; init; } = Array.Empty<ChaosExperiment>();
}
```

## 14. API 版本管理


### 14.1 版本策略

API 必须支持平滑升级，避免破坏性变更影响客户端：

| 策略 | 优点 | 缺点 | 适用场景 |
|------|------|------|----------|
| URL 版本 (`/api/v1/`) | 明确、简单 | URL 变更 | 公开 API |
| Header 版本 (`Accept: application/vnd.insight.v1+json`) | URL 保持 | 不够直观 | 内部 API |
| Query 版本 (`?api-version=1`) | 灵活 | 可能被忽略 | 快速迭代 |

本系统推荐：**URL 版本为主 + Header 版本为辅**

### 14.2 URL 版本实现

```csharp
// 版本化控制器
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
public class SystemController : ControllerBase
{
    [HttpGet("status")]
    [MapToApiVersion("1.0")]
    public async Task<IActionResult> GetStatusV1()
    {
        // v1.0 实现
        return Ok(new { Status = "Normal" });
    }
    
    [HttpGet("status")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> GetStatusV2()
    {
        // v2.0 实现（扩展字段）
        return Ok(new { Status = "Normal", SecurityLevel = "Normal", Uptime = "24h" });
    }
}
```

```csharp
// Program.cs 版本配置
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),           // URL: /api/v1/
        new HeaderApiVersionReader("X-Api-Version") // Header: X-Api-Version
    );
});
```

### 14.3 版本废弃策略

```csharp
// 废弃版本中间件
public class DeprecatedApiMiddleware
{
    public async Task InvokeAsync(HttpContext context)
    {
        var version = context.GetRequestedApiVersion();
        
        if (version.MajorVersion == 1 && version.MinorVersion == 0)
        {
            context.Response.Headers["Deprecation"] = "true";
            context.Response.Headers["Sunset"] = "Sat, 01 Jan 2027 00:00:00 GMT";
            context.Response.Headers["Link"] = "<https://api.insight.com/v2/system/status>; rel=\"successor-version\"";
        }
        
        await _next(context);
    }
}
```

### 14.4 版本演进规则

| 变更类型 | 版本影响 | 示例 |
|----------|----------|------|
| 新增 API | 小版本升级 | v1.0 → v1.1 |
| 新增字段 | 小版本升级 | 返回值增加 `Uptime` |
| 废弃字段 | 小版本升级 + 标记 | `[Obsolete]` |
| 移除字段 | 大版本升级 | v1.0 → v2.0 |
| 改变行为 | 大版本升级 | v1.0 → v2.0 |
| 移除 API | 大版本升级 + 废弃期 | 废弃 6 个月后移除 |

---

## 15. 系统初始化与启动时序

### 15.1 启动阶段划分

```
┌─────────────────────────────────────────────────────────────────┐
│                        系统启动流程                               │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  [1] 环境验证                                                    │
│      ├─ 配置完整性检查                                           │
│      ├─ 依赖服务连通性                                           │
│      └─ 密钥材料可用性                                           │
│           ▼                                                      │
│  [2] 基础设施就绪                                               │
│      ├─ 数据库连接验证                                            │
│      ├─ Redis 连接验证                                           │
│      └─ 消息队列连接验证                                          │
│           ▼                                                      │
│  [3] 核心服务初始化                                              │
│      ├─ 授权服务初始化                                           │
│      ├─ 完整性基线加载                                           │
│      └─ 安全等级恢复                                             │
│           ▼                                                      │
│  [4] 管道注册                                                    │
│      ├─ MediatR Behavior 注册                                   │
│      └─ 中间件链构建                                             │
│           ▼                                                      │
│  [5] 健康检查就绪                                               │
│      └─ /health/ready 返回 200                                  │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

### 15.2 启动检查器实现

```csharp
public class StartupHealthChecker
{
    public async Task<StartupCheckResult> PerformFullCheckAsync()
    {
        var results = new List<CheckItemResult>();
        
        // 1. 配置检查
        results.Add(await CheckConfigurationAsync());
        
        // 2. 数据库连接
        results.Add(await CheckDatabaseConnectionAsync());
        
        // 3. Redis 连接
        results.Add(await CheckRedisConnectionAsync());
        
        // 4. 密钥材料
        results.Add(await CheckKeyMaterialAsync());
        
        // 5. 授权服务
        results.Add(await CheckLicenseServiceAsync());
        
        return new StartupCheckResult
        {
            IsHealthy = results.All(r => r.IsPassed),
            CheckResults = results
        };
    }
    
    private async Task<CheckItemResult> CheckDatabaseConnectionAsync()
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            return new CheckItemResult("Database", true);
        }
        catch (Exception ex)
        {
            return new CheckItemResult("Database", false, ex.Message);
        }
    }
}
```

### 15.3 依赖健康就绪

```csharp
// 依赖检查与等待策略
public class DependencyReadinessChecker
{
    private readonly Dictionary<string, DependencyConfig> _dependencies;
    
    public async Task<bool> WaitForDependenciesAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        
        foreach (var dep in _dependencies.Values)
        {
            while (DateTime.UtcNow < deadline)
            {
                if (await CheckDependencyAsync(dep))
                {
                    _logger.LogInformation("依赖 {Name} 已就绪", dep.Name);
                    break;
                }
                    
                await Task.Delay(dep.RetryInterval);
            }
            
            if (DateTime.UtcNow >= deadline)
            {
                _logger.LogError("依赖 {Name} 在 {Timeout} 内未就绪", dep.Name, timeout);
                return false;
            }
        }
        
        return true;
    }
}

public class DependencyConfig
{
    public string Name { get; init; } = "";
    public Func<Task<bool>> CheckFunc { get; init; } = () => Task.FromResult(true);
    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromSeconds(5);
    public bool IsCritical { get; init; } = true;
}
```

### 15.4 优雅启动

```csharp
// Program.cs
public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddHostedService<StartupHealthCheckHostedService>();
        var app = builder.Build();
        
        await app.StartAsync();
        var readiness = app.Services.GetRequiredService<DependencyReadinessChecker>();
        if (!await readiness.WaitForDependenciesAsync(TimeSpan.FromMinutes(2)))
        {
            Environment.Exit(1);
        }
        
        await app.WaitForShutdownAsync();
    }
}

public class StartupHealthCheckHostedService : IHostedService
{
    private readonly StartupHealthChecker _healthChecker;

    public StartupHealthCheckHostedService(StartupHealthChecker healthChecker)
    {
        _healthChecker = healthChecker;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var checkResult = await _healthChecker.PerformFullCheckAsync();
        if (!checkResult.IsHealthy)
        {
            throw new InvalidOperationException("启动检查失败");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

---

## 16. 配置管理方案

### 16.1 配置分类

| 分类 | 示例 | 存储位置 |
|------|------|----------|
| 环境配置 | ASPNETCORE_ENVIRONMENT | 环境变量 |
| 连接字符串 | DB、Redis，MQ | Azure Key Vault |
| 密钥材料 | API Key、Client Secret | Azure Key Vault |
| 功能开关 | FeatureFlags | Azure App Configuration |
| 应用配置 | 业务规则、阈值 | appsettings.json + Key Vault |

### 16.2 Azure Key Vault 集成

```csharp
// 配置 Key Vault
builder.Configuration.AddAzureKeyVault(new Uri($"https://{builder.Configuration["KeyVaultName"]}.vault.azure.net/"),
    new DefaultAzureCredential());
    
// 敏感配置定义
public class SecretConfig
{
    public string DbConnectionString => builder.Configuration["ConnectionStrings:DefaultConnection"]!;
    public string RedisConnectionString => builder.Configuration["Redis:ConnectionString"]!;
    public string JwtSecret => builder.Configuration["Auth:JwtSecret"]!;
    public string HsmApiKey => builder.Configuration["Hsm:ApiKey"]!;
}
```

### 16.3 配置刷新机制

```csharp
// 配置热更新（无需重启）
public class ConfigurationRefresher : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly AzureAppConfigurationRefresher _refresher;
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _refresher.RefreshAsync();
                _logger.LogInformation("配置已刷新");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "配置刷新失败");
            }
            
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
```

### 16.4 本地开发配置

```csharp
// appsettings.Development.json（不提交到版本控制）
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=Insight;..."
  },
  "Auth": {
    "JwtSecret": "dev-secret-key-min-32-chars-long"
  }
}
```

---

## 17. 分布式追踪方案

### 17.1 OpenTelemetry 集成

```csharp
// Program.cs
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService("Insight"))
    .WithTracing(tracing => tracing
        .AddSource("Insight")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddJaegerExporter(options =>
        {
            options.AgentHost = "jaeger";
            options.AgentPort = 6831;
        }));
```

### 17.2 追踪上下文传播

```csharp
// MediatR Pipeline 中传播 TraceId
public class TracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var activity = Activity.Current;
        
        if (activity is null)
            activity = new Activity("MediatR.Execute");
            
        activity.SetTag("request.type", typeof(TRequest).Name);
        
        using var scope = activity.Start();
        
        try
        {
            return await next();
        }
        catch (Exception ex)
        {
            activity.SetTag("error", true);
            activity.SetTag("error.message", ex.Message);
            throw;
        }
    }
}
```

### 17.3 自定义追踪事件

```csharp
public class LicenseServiceWithTracing : ILicenseService
{
    private readonly ILicenseService _inner;
    private readonly ActivitySource _activitySource;
    
    public async Task<LicenseStatus> GetStatusAsync()
    {
        using var activity = _activitySource.StartActivity("LicenseService.GetStatus");
        
        activity?.SetTag("license.type", "validation");
        
        try
        {
            var result = await _inner.GetStatusAsync();
            activity?.SetTag("license.valid", result.IsValid);
            return result;
        }
        catch (Exception ex)
        {
            activity?.SetTag("error", true);
            throw;
        }
    }
}
```

### 17.4 追踪采样策略

```csharp
// 高流量时采样 10%
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.1))));
```

### 17.5 追踪与审计日志联动

分布式追踪与审计日志的联动是金融级系统可观测性的关键：

#### 17.5.1 联动架构

```
┌─────────────────────────────────────────────────────────────────┐
│                    追踪与审计联动架构                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│   请求入口                                                       │
│      │                                                          │
│      ▼                                                          │
│   [MediatR Pipeline]                                           │
│      ├─ AuthenticationBehavior (创建 Activity)                  │
│      ├─ TracingBehavior (设置 TraceId)                          │
│      ├─ AuditBehavior (写入审计日志 + TraceId)                 │
│      └─ Handler                                                │
│               │                                                 │
│               ▼                                                 │
│   [OpenTelemetry] ──────▶ [Jaeger/Zipkin]                     │
│        │                                                        │
│        │ TraceId                                               │
│        ▼                                                        │
│   [审计日志] ◀───────────────────────────────── 关联查询         │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

#### 17.5.2 AuditEntry 模型扩展

```csharp
// 审计日志实体（包含追踪上下文）
public class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    // 请求标识
    public string RequestId { get; set; } = string.Empty;
    
    // 分布式追踪标识（关键：关联追踪系统）
    public string TraceId { get; set; } = string.Empty;
    public string? SpanId { get; set; }
    
    // 业务上下文
    public string Action { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? IpAddress { get; set; }
    
    // 执行结果
    public int DurationMs { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorCode { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

#### 17.5.3 联动查询示例

```csharp
// 通过 TraceId 关联查询追踪与审计数据
public class TracingAuditQueryService
{
    public async Task<TracedOperation> GetFullTraceAsync(string traceId)
    {
        // 1. 从 Jaeger 获取分布式追踪数据
        var traceData = await _jaegerClient.GetTraceAsync(traceId);
        
        // 2. 从审计日志获取本地执行记录
        var auditLogs = await _auditRepo.QueryByTraceIdAsync(traceId);
        
        // 3. 组装完整调用链
        return new TracedOperation
        {
            TraceId = traceId,
            Spans = traceData.Spans,
            LocalAudits = auditLogs
        };
    }
}
```

#### 17.5.4 追踪数据安全边界

分布式追踪数据可能包含敏感信息，需要明确安全边界：

##### 敏感信息脱敏

```csharp
// 追踪数据脱敏中间件
public class TelemetrySanitizer
{
    public Activity EnrichWithUserContext(Activity activity, ClaimsPrincipal user)
    {
        // 仅记录用户 ID 哈希，不记录明文
        activity.SetTag("user.id", ComputeHash(user.GetUserId()));
        
        // 禁止记录敏感字段
        // ❌ activity.SetTag("user.password", password);
        // ❌ activity.SetTag("request.creditCard", cardNumber);
        // ❌ activity.SetTag("response.licenseKey", licenseKey);
        
        return activity;
    }
}
```

##### TraceId 输出控制

```csharp
// TraceId 是否输出到响应头
public class TraceIdResponseHeaderMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var activity = Activity.Current;
        
        if (activity is not null)
        {
            // 开发环境输出完整 TraceId
            if (_environment.IsDevelopment())
            {
                context.Response.Headers["X-Trace-Id"] = activity.Id;
            }
            else
            {
                // 生产环境：仅输出简化 TraceId（不含父 span 信息）
                context.Response.Headers["X-Trace-Id"] = activity.TraceId.ToString();
            }
        }
        
        await next(context);
    }
}
```

##### 追踪后端访问控制

```yaml
# Jaeger 访问控制配置
jaeger:
  query:
    # 仅内网访问
    host: jaeger-query.internal.insight.com
    
  # 启用基本认证
  basic_auth:
    username: readonly
    password: ${JAEGER_PASSWORD}
    
  # 审计日志记录所有查询
  audit_log: true
```

| 安全要求 | 实现方式 |
|----------|----------|
| 传输加密 | TLS 1.3 |
| 访问认证 | Basic Auth / API Key |
| 访问授权 | 内网 + 只读账号 |
| 敏感字段过滤 | TelemetrySanitizer 中间件 |
| 查询审计 | 记录所有 Trace 查询 |

---

## 18. 消息队列集成方案

### 18.1 队列选型

| 特性 | RabbitMQ | Kafka |
|------|-----------|-------|
| 吞吐量 | 中 | 高 |
| 消息持久化 | 支持 | 支持 |
| 死信队列 | 原生支持 | 需额外配置 |
| 适用场景 | 通用（审计/通知） | 日志/大数据 |

本系统审计日志推荐使用 **RabbitMQ**（死信队列更易配置）。

### 18.2 审计日志队列实现

### 18.2.1 AuditLogOutbox 消费 Worker

Outbox Worker 负责轮询 AuditLogOutbox 未处理记录，生成防篡改哈希链并签名，写入 SecurityAuditLogs。
**注意**：此 Worker 必须作为单例运行（或使用分布式锁），以保证哈希链的严格顺序。

```csharp
public class AuditOutboxWorker : BackgroundService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IAuditSigner _signer;
    private readonly IAuditMessagePublisher _publisher;
    private readonly ILogger<AuditOutboxWorker> _logger;
    private readonly IDistributedLock _distributedLock; // 【v3.4 新增】Redis RedLock 防止多实例竞争

    public AuditOutboxWorker(
        IDbContextFactory<AppDbContext> contextFactory,
        IAuditSigner signer,
        IAuditMessagePublisher publisher,
        ILogger<AuditOutboxWorker> logger,
        IDistributedLock distributedLock)
    {
        _contextFactory = contextFactory;
        _signer = signer;
        _publisher = publisher;
        _logger = logger;
        _distributedLock = distributedLock;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try 
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing audit outbox batch");
            }
            
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        // 【v3.4 新增】使用 Redis RedLock 确保多实例场景下只有一个 Worker 执行处理
        // 锁超时时间设为 30 秒，防止 Worker 崩溃导致死锁
        await using var lockHandle = await _distributedLock.AcquireAsync(
            "audit_outbox_lock",
            TimeSpan.FromSeconds(30),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(200),
            ct);
        
        if (!lockHandle.IsAcquired)
        {
            // 未能获取锁，说明其他实例正在处理，跳过本次轮询
            _logger.LogDebug("Another instance is processing audit outbox, skipping this round");
            return;
        }

        using var context = _contextFactory.CreateDbContext();

        // 1. 获取当前链的最后一个哈希（用于链接）
        var lastLog = await context.SecurityAuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.CurrentHash)
            .FirstOrDefaultAsync(ct);
            
        string previousHash = lastLog ?? "0000000000000000000000000000000000000000000000000000000000000000"; // 创世哈希

        // 2. 获取未处理的 Outbox 记录
        var batch = await context.AuditLogOutbox
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.CreatedAt) // 必须严格按时间排序
            .Take(200)
            .ToListAsync(ct);

        if (!batch.Any()) return;

        foreach (var item in batch)
        {
            // 3. 生成带哈希链的签名记录
            // Sign 方法内部实现：CurrentHash = SHA256(Payload + PreviousHash + Timestamp)
            var signedLog = _signer.Sign(item.Payload, item.CreatedAt, previousHash);
            
            context.SecurityAuditLogs.Add(signedLog);
            
            // 更新 previousHash 为当前记录的哈希，供下一条使用
            previousHash = signedLog.CurrentHash;
            
            item.ProcessedAt = DateTime.UtcNow;

            // 4. 发布已签名的审计日志（可选）
            await _publisher.PublishAsync(signedLog, ct);
        }

        await context.SaveChangesAsync(ct);
    }
}
```

```csharp
// 消息生产者
public class AuditMessagePublisher : IAuditMessagePublisher
{
    private readonly IModel _channel;
    
    public Task PublishAsync(SecurityAuditLog log, CancellationToken ct)
    {
        return Task.Run(() => 
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(log);
            
            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = log.Id.ToString();
            properties.Headers = new Dictionary<string, object>
            {
                ["x-audit-timestamp"] = log.CreatedAt.Ticks,
                ["x-audit-trace-id"] = log.TraceId ?? ""
            };
            
            _channel.BasicPublish(
                exchange: "audit.exchange",
                routingKey: "audit.log",
                basicProperties: properties,
                body: body);
        }, ct);
    }
}
```

### 18.3 死信队列配置

```csharp
// 死信队列交换机与队列
public void ConfigureDeadLetterQueues(IModel channel)
{
    // 死信交换机
    channel.ExchangeDeclare("audit.dlx", ExchangeType.Direct, durable: true);
    
    // 死信队列
    channel.QueueDeclare("audit.dlq", durable: true, exclusive: false, autoDelete: false);
    channel.QueueBind("audit.dlq", "audit.dlx", "dead-letter");
    
    // 主队列配置（TTL 1小时）
    var args = new Dictionary<string, object>
    {
        ["x-dead-letter-exchange"] = "audit.dlx",
        ["x-dead-letter-routing-key"] = "dead-letter",
        ["x-message-ttl"] = 3600000  // 1小时
    };
    
    channel.QueueDeclare("audit.queue", durable: true, exclusive: false, autoDelete: false, arguments: args);
}
```

### 18.4 重试策略

```csharp
// 消费者重试实现
public class AuditConsumer : AsyncDefaultBasicConsumer
{
    public override async Task HandleBasicDeliver(string consumerTag, ulong deliveryTag, 
        bool redelivered, string exchange, string routingKey, 
        IBasicProperties properties, ReadOnlyMemory<byte> body)
    {
        try
        {
            var entry = JsonSerializer.Deserialize<AuditEntry>(body.Span);
            ProcessAuditEntry(entry);
            
            _channel.BasicAck(deliveryTag, false);
        }
        catch (Exception ex)
        {
            var retryCount = GetRetryCount(properties);
            
            if (retryCount >= 3)
            {
                // 超过重试次数，进入死信队列
                _channel.BasicNack(deliveryTag, false, false);
            }
            else
            {
                // 重试延迟
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, retryCount)));
                _channel.BasicNack(deliveryTag, false, true);
            }
        }
    }
}
```

---

## 19. 缓存失效策略完善

### 19.1 缓存分层架构

```
请求 → [L1: MemoryCache] → [L2: Redis] → [L3: Database]
         │                      │
         │  命中                  │  未命中
         ▼                      ▼
      返回缓存               查询数据库并回填
```

### 19.2 L1 + L2 缓存实现

```csharp
public class TwoLevelCacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IRedisCache _redisCache;
    
    public async Task<T?> GetAsync<T>(string key)
    {
        // L1 查找

        if (_memoryCache.TryGetValue(key, out T? l1Value))
            return l1Value;
        
        // L2 查找
        var l2Value = await _redisCache.GetAsync<T>(key);
        if (l2Value is not null)
        {
            // 回填 L1
            _memoryCache.Set(key, l2Value, TimeSpan.FromMinutes(5));
        }
        
        return l2Value;
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        // 同时写入 L1 和 L2
        var l1Expiry = TimeSpan.FromMinutes(5);
        var l2Expiry = expiry ?? TimeSpan.FromMinutes(30);
        
        _memoryCache.Set(key, value, l1Expiry);
        await _redisCache.SetAsync(key, value, l2Expiry);
    }
    
    public async Task InvalidateAsync(string key)
    {
        // 同时失效 L1 和 L2
        _memoryCache.Remove(key);
        await _redisCache.RemoveAsync(key);
    }
}
```

### 19.3 Bloom Filter 防缓存穿透

```csharp
// 使用 Bloom Filter 防止缓存击穿
public class BloomFilterCacheService : ICacheService
{
    private readonly IBloomFilter _bloomFilter;
    private readonly ICacheService _cacheService;
    private readonly ILicenseRepository _repository;
    
    public async Task<LicenseStatus?> GetLicenseStatusAsync(string licenseKey)
    {
        // 1. Bloom Filter 快速判断 key 是否可能存在
        if (!_bloomFilter.MightContain(licenseKey))
        {
            // Bloom Filter 判断不存在，直接返回（无需查询 Redis/DB）
            return null;
        }
        
        // 2. 缓存查询
        return await _cacheService.GetAsync<LicenseStatus>($"license:{licenseKey}");
    }
    
    public async Task SetLicenseStatusAsync(string licenseKey, LicenseStatus status)
    {
        // 1. 写入缓存
        await _cacheService.SetAsync($"license:{licenseKey}", status);
        
        // 2. 添加到 Bloom Filter（初始化或增量添加）
        _bloomFilter.Add(licenseKey);
    }
}
```

### 19.4 主动失效策略

```csharp
// 事件驱动的主动缓存失效
public class CacheInvalidationHandler : INotificationHandler<SecurityLevelChangedEvent>
{
    public async Task Handle(SecurityLevelChangedEvent notification, CancellationToken ct)
    {
        // 安全等级变更时，主动失效相关缓存
        await _cacheService.InvalidateAsync("security:current:level");
        await _cacheService.InvalidateAsync("license:validation:result");
        
        _logger.LogInformation("安全等级变更，缓存已失效");
    }
}
```

### 19.5 多实例 L1 缓存一致性

在多实例部署环境下，各实例的 L1（MemoryCache）独立运行，可能导致数据不一致：

#### 20.5.1 问题分析

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│  Instance 1 │     │  Instance 2 │     │  Instance 3 │
│  L1: A=1    │     │  L1: A=1    │     │  L1: A=2    │  ← 数据不一致
│  L2: A=2    │     │  L2: A=2    │     │  L2: A=2    │
└─────────────┘     └─────────────┘     └─────────────┘
        │                                           │
        └──────────────────┬──────────────────────┘
                           ▼
                    [Redis L2]
```

#### 20.5.2 Redis Pub/Sub 广播失效

```csharp
// 缓存失效消息
public class CacheInvalidationMessage
{
    public string Key { get; set; } = string.Empty;
    public string Action { get; set; } = "invalidate"; // invalidate / update
    public string? NewValue { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

// 支持 Pub/Sub 的缓存服务
public class PubSubTwoLevelCacheService : ITwoLevelCacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IRedisCache _redisCache;
    private readonly ISubscriber _subscriber;
    private readonly string _instanceId;
    
    public PubSubTwoLevelCacheService(IRedisClient redis)
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _redisCache = redis;
        _subscriber = redis.GetSubscriber();
        _instanceId = Guid.NewGuid().ToString("N")[..8];
        
        // 订阅失效消息频道
        _subscriber.SubscribeAsync("cache:invalidate", OnInvalidationMessage);
    }
    
    private Task OnInvalidationMessage(RedisChannel channel, RedisValue message)
    {
        var invalidation = JsonSerializer.Deserialize<CacheInvalidationMessage>(message!);
        
        if (invalidation is not null)
        {
            // 本地 L1 也失效（即使不是自己触发的）
            _memoryCache.Remove(invalidation.Key);
            _logger.LogDebug("实例 {Instance} 收到缓存失效消息: {Key}", _instanceId, invalidation.Key);
        }
        
        return Task.CompletedTask;
    }
    
    public async Task InvalidateAsync(string key)
    {
        // 1. 失效 L2
        await _redisCache.RemoveAsync(key);
        
        // 2. 广播给所有实例
        var message = new CacheInvalidationMessage { Key = key };
        await _subscriber.PublishAsync("cache:invalidate", JsonSerializer.Serialize(message));
        
        // 3. 失效本实例 L1
        _memoryCache.Remove(key);
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        // 1. 写入 L2
        await _redisCache.SetAsync(key, value, expiry);
        
        // 2. 广播更新（可选：带新值，其他实例可直接更新 L1）
        var message = new CacheInvalidationMessage 
        { 
            Key = key, 
            Action = "update",
            NewValue = JsonSerializer.Serialize(value)
        };
        await _subscriber.PublishAsync("cache:invalidate", JsonSerializer.Serialize(message));
        
        // 3. 更新本实例 L1
        _memoryCache.Set(key, value, TimeSpan.FromMinutes(5));
    }
}
```

#### 20.5.3 一致性保证

| 策略 | 延迟 | 一致性 | 适用场景 |
|------|------|--------|----------|
| Write-Through | 低 | 强一致 | 关键数据（安全等级） |
| Write-Through + Pub/Sub | 中 | 最终一致 | 一般业务数据 |
| Read-Through | 高 | 弱一致 | 变化不频繁的数据 |

---

## 20. 数据库迁移策略

### 20.1 迁移工具选型

| 工具 | 优点 | 适用场景 |
|------|------|----------|
| EF Core Migrations | 集成方便 | 中小项目 |
| FluentMigrator | 独立、可版本化 | 大型项目 |

本系统推荐 **FluentMigrator**（版本化管理更清晰）。

### 20.2 迁移目录结构

```
Migrations/
├── 2026_02_01_001_CreateInitialSchema.sql
├── 2026_02_15_002_AddAuditLogsTable.sql
├── 2026_03_01_003_AddLicenseTable.sql
└── _README.md
```

### 20.3 迁移执行器

```csharp
// 迁移服务
public class MigrationService : IMigrationService
{
    public async Task MigrateAsync()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        
        // 确保迁移表存在
        await EnsureMigrationTableAsync(connection);
        
        // 获取已执行的迁移
        var appliedMigrations = await GetAppliedMigrationsAsync(connection);
        
        // 获取所有迁移脚本
        var allMigrations = GetMigrationScripts();
        
        // 执行未应用的迁移
        foreach (var migration in allMigrations.Except(appliedMigrations))
        {
            await ExecuteMigrationAsync(connection, migration);
            await RecordMigrationAsync(connection, migration);
            
            _logger.LogInformation("已执行迁移: {Migration}", migration);
        }
    }
}
```

### 20.4 回滚策略

```csharp
// 回滚命令
public class RollbackCommand
{
    [Option("steps", Required = true, Description = "回滚的迁移步数")]
    public int Steps { get; set; }
}

public async Task RollbackAsync(int steps)
{
    var connectionString = _configuration.GetConnectionString("DefaultConnection");
    
    using var connection = new SqlConnection(connectionString);
    connection.Open();
    
    var migrationsToRollback = await GetRecentMigrationsAsync(connection, steps);
    
    foreach (var migration in migrationsToRollback)
    {
        var rollbackScript = GetRollbackScript(migration);
        
        await ExecuteSqlAsync(connection, rollbackScript);
        await DeleteMigrationRecordAsync(connection, migration);
        
        _logger.LogWarning("已回滚迁移: {Migration}", migration);
    }
}
```

### 20.5 零停机迁移

```csharp
// 零停机迁移策略：先加后删
public class ZeroDowntimeMigration
{
    // 步骤 1: 添加新列（允许 null）
    public const string Step1_AddColumn = @"
        ALTER TABLE Users ADD NewColumn NVARCHAR(50) NULL;
    ";
    
    // 步骤 2: 更新新列数据
    public const string Step2_UpdateData = @"
        UPDATE Users SET NewColumn = OldColumn;
    ";
    
    // 步骤 3: 将新列设为必填
    public const string Step3_SetNotNull = @"
        ALTER TABLE Users ALTER COLUMN NewColumn NVARCHAR(50) NOT NULL;
    ";
    
    // 步骤 4: 删除旧列
    public const string Step4_DropOldColumn = @"
        ALTER TABLE Users DROP COLUMN OldColumn;
    ";
}
```

#### 21.5.1 迁移与分布式锁联动

零停机迁移期间需要防止并发写入导致数据不一致：

```csharp
// 迁移服务（集成分布式锁）
public class MigrationService : IMigrationService
{
    private readonly IDistributedLock _distributedLock;
    private readonly IMigrationRepository _migrationRepo;
    
    public async Task MigrateAsync(MigrationOptions options)
    {
        // 1. 获取迁移锁（防止多实例同时迁移）
        await using var lockHandle = await _distributedLock.AcquireAsync(
            "migration:lock",
            TimeSpan.FromMinutes(30),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(500));
            
        if (!lockHandle.IsAcquired)
        {
            throw new InvalidOperationException("另一实例正在执行迁移");
        }
        
        // 2. 标记迁移开始（写入迁移锁表）
        await _migrationRepo.StartMigrationAsync(options);
        
        // 3. 执行迁移步骤
        foreach (var step in options.Steps)
        {
            await ExecuteStepAsync(step);
            
            // 步骤间等待，确保所有实例同步
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
        
        // 4. 标记迁移完成
        await _migrationRepo.CompleteMigrationAsync(options);
    }
}
```

#### 21.5.2 迁移锁监控

```yaml
# 迁移锁监控告警
- alert: MigrationLockHeld
  expr: redis_key_exists{migration:lock} == 1
  for: 30m
  labels:
    severity: high
  annotations:
    summary: "迁移锁持有时间过长"
    description: "数据库迁移锁已持有超过 30 分钟"
```

---

## 21. 并发控制方案

### 21.1 乐观锁实现

```csharp
// 实体配置
public class LockRecordConfiguration : IEntityTypeConfiguration<LockRecord>
{
    public void Configure(EntityTypeBuilder<LockRecord> builder)
    {
        builder.Property(x => x.RowVersion)
            .IsRequired()
            .IsRowVersion();  // 乐观锁
    }
}

// 服务层使用
public async Task<bool> UpdateLockRecordAsync(LockRecord record)
{
    try
    {
        _context.LockRecords.Update(record);
        await _context.SaveChangesAsync();
        return true;
    }
    catch (DbUpdateConcurrencyException)
    {
        // 乐观锁冲突，刷新并重试
        var entry = _context.Entry(record);
        await entry.ReloadAsync();
        
        // 业务逻辑判断是否重试
        return false;
    }
}
```

### 21.2 分布式锁（Redis RedLock）

```csharp
public class RedisDistributedLock : IDistributedLock
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisDistributedLock(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    public async Task<IDistributedLockHandle> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken ct = default)
    {
        var lockKey = $"lock:{resource}";
        var deadline = DateTime.UtcNow.Add(waitTime);

        while (DateTime.UtcNow < deadline)
        {
            var lockValue = Guid.NewGuid().ToString();
            var acquired = await _db.StringSetAsync(
                lockKey,
                lockValue,
                expiry,
                When.NotExists);

            if (acquired)
                return new LockHandle(_db, lockKey, lockValue, true);

            await Task.Delay(retryTime, ct);
        }

        return new LockHandle(_db, lockKey, null, false);
    }

    private class LockHandle : IDistributedLockHandle
    {
        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string? _value;
        public bool IsAcquired { get; }
        private bool _disposed;

        public LockHandle(IDatabase db, string key, string? value, bool isAcquired)
        {
            _db = db;
            _key = key;
            _value = value;
            IsAcquired = isAcquired;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;

            if (!IsAcquired || string.IsNullOrWhiteSpace(_value))
                return;

            var script = @"
                if redis.call('get', KEYS[1]) == ARGV[1] then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end
            ";

            await _db.ScriptEvaluateAsync(script, new RedisKey[] { _key }, new RedisValue[] { _value });
        }
    }
}
```

### 21.3 使用场景规范

| 场景 | 锁类型 | 说明 |
|------|--------|------|
| 单实例更新 | 乐观锁 | EF Core RowVersion |
| 跨实例互斥 | Redis RedLock | 分布式环境 |
| 定时任务防重 | 锁表 + 状态 | 数据库唯一约束 |
| 库存扣减 | Redis RedLock | 高并发场景 |

```csharp
public async Task<bool> DecrementInventoryAsync(string productId, int quantity)
{
    await using var lockHandle = await _distributedLock.AcquireAsync(
        $"inventory:{productId}",
        TimeSpan.FromSeconds(10),
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(50));
        
    if (!lockHandle.IsAcquired)
        return false;  // 获取锁失败
        
    var product = await _inventoryRepo.GetAsync(productId);
    if (product.Stock < quantity)
        return false;
        
    product.Stock -= quantity;
    await _inventoryRepo.UpdateAsync(product);
    
    return true;
}
```

---

## 22. IP 级别全局限流

### 22.1 Nginx 层限流配置

```nginx
# /etc/nginx/nginx.conf
http {
    # 限流配置
    limit_req_zone $binary_remote_addr zone=api_limit:10m rate=100r/s;
    limit_conn_zone $binary_remote_addr zone=conn_limit:10m;
    
    server {
        location /api/ {
            # IP 级别请求频率限流
            limit_req zone=api_limit burst=200 nodelay;
            
            # IP 级别连接数限流
            limit_conn conn_limit 50;
            
            # 返回 429 时的显示信息
            limit_req_status 429;
            limit_conn_status 429;
            
            proxy_pass http://insight_backend;
        }
        
        # 白名单（不限流）
        location /api/health {
            limit_req off;
            proxy_pass http://insight_backend;
        }
    }
}
```

### 22.2 API Gateway 层限流

```csharp
// YARP 限流中间件
public class IpRateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimiter _redisRateLimiter;
    
    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString();
        
        // 全局限流：每个 IP 每秒最多 1000 请求
        var allowed = await _redisRateLimiter.TryAcquireAsync(
            $"ratelimit:ip:{clientIp}",
            permits: 1000,
            window: TimeSpan.FromSeconds(1));
            
        if (!allowed)
        {
            context.Response.StatusCode = 429;
            context.Response.Headers["Retry-After"] = "1";
            await context.Response.WriteAsync("Rate limit exceeded");
            return;
        }
        
        await _next(context);
    }
}
```

### 22.3 应用层限流（双重防护）

```
┌─────────────────────────────────────────────────────────────┐
│                      限流防护层级                            │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│   请求入口                                                   │
│      │                                                      │
│      ▼                                                      │
│   [Nginx IP 限流] ─────── 超过阈值 ──▶ 429 直接返回         │
│      │                                                      │
│      │  通过                                                │
│      ▼                                                      │
│   [API Gateway 限流] ── 超过阈值 ──▶ 429 直接返回           │
│      │                                                      │
│      │  通过                                                │
│      ▼                                                      │
│   [应用层限流] ──── 超过阈值 ──▶ 429 + 记录审计             │
│      │                                                      │
│      │  通过                                                │
│      ▼                                                      │
│    业务处理                                                  │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

---

## 23. GraphQL 与 WebSocket 适配

### 23.1 GraphQL 管道适配

#### 24.1.1 请求处理

```csharp
// GraphQL 请求也经过 MediatR 管道
public class GraphQLQueryMiddleware
{
    public async Task<object> ExecuteAsync(ResolveFieldContext context)
    {
        var request = new GraphQLMediatRRequest
        {
            FieldName = context.FieldName,
            Arguments = context.Arguments,
            User = context.User
        };
        
        // 通过 MediatR 管道执行
        var result = await _mediator.Send(request);
        
        return result;
    }
}

// 定义 GraphQL -> MediatR 映射
public class GraphQLMapping : ObjectGraphType<Query>
{
    public GraphQLMapping()
    {
        FieldAsync<SystemStatusType>("systemStatus",
            resolve: async context =>
            {
                var query = new GetSystemStatusQuery();
                return await _mediator.Send(query);
            });
    }
}
```

#### 24.1.2 GraphQL 安全管控

GraphQL 请求必须经过认证/授权管道：

```csharp
// GraphQL 认证：从 HTTP Header 获取 Token
public class GraphQLAuthenticationMiddleware
{
    public async Task InvokeAsync(HttpContext context)
    {
        var token = context.Request.Headers["Authorization"].FirstOrDefault();
        
        if (!string.IsNullOrEmpty(token) && token.StartsWith("Bearer "))
        {
            var principal = _tokenService.ValidateJwt(token[7..]);
            if (principal is not null)
            {
                context.User = principal;
            }
        }
        
        await _next(context);
    }
}

// GraphQL 授权：字段级别权限控制
public class GraphQLAuthorizationMiddleware
{
    public async Task<object> ExecuteAsync(ResolveFieldContext context)
    {
        var field = context.FieldDefinition;
        var requiredPermission = field.GetMetadata<string>("permission");
        
        if (!string.IsNullOrEmpty(requiredPermission))
        {
            if (!context.User.HasPermission(requiredPermission))
            {
                throw new ForbiddenException($"缺少权限: {requiredPermission}");
            }
        }
        
        return await _next(context);
    }
}

// 字段权限定义
public class SecureGraphQLMapping : ObjectGraphType<Query>
{
    public SecureGraphQLMapping()
    {
        FieldAsync<SystemStatusType>("systemStatus",
            resolve: async context => await _mediator.Send(new GetSystemStatusQuery()))
            .RequiresPermission("system.view");  // 声明式权限
    }
}
```

#### 24.1.3 GraphQL N+1 查询防护（DataLoader）

```csharp
// 使用 DataLoader 批量加载数据，避免 N+1 查询
public class LicenseDataLoader : DataLoaderBase<Guid, LicenseStatus>
{
    private readonly ILicenseService _licenseService;
    
    public LicenseDataLoader(ILicenseService licenseService)
    {
        _licenseService = licenseService;
    }
    
    protected override async Task<IReadOnlyList<LicenseStatus?>> LoadAsync(
        IReadOnlyList<Guid> keys, CancellationToken cancellationToken)
    {
        // 批量查询，而非逐个查询
        var results = await _licenseService.GetBatchStatusAsync(keys, cancellationToken);
        return keys.Select(k => results.GetValueOrDefault(k)).ToList();
    }
}

// Field Resolver 使用 DataLoader
public class UserGraphQLMapping : ObjectGraphType<User>
{
    public UserGraphQLMapping()
    {
        FieldAsync<LicenseStatusType>("licenseStatus",
            resolve: async context =>
            {
                var userId = context.Source.Id;
                // DataLoader 自动批量处理
                return await context.DataLoader<Guid, LicenseStatus>().LoadAsync(userId);
            });
    }
}
```

### 23.2 WebSocket 管道适配

#### 24.2.1 WebSocket 安全管控

WebSocket 连接升级时必须进行 Token 校验：

```csharp
// WebSocket 中间件：连接升级时校验 Token
public class WebSocketAuthenticationMiddleware
{
    public async Task HandleWebSocketAsync(WebSocket webSocket, HttpContext context)
    {
        // 1. 从 Query String 获取 Token（推荐：wss://api.insight.com/ws?token=xxx）
        var token = context.Request.Query["token"].FirstOrDefault();
        
        // 或从子协议获取（Sec-WebSocket-Protocol）
        if (string.IsNullOrEmpty(token))
        {
            token = context.Request.Headers["Sec-WebSocket-Protocol"].FirstOrDefault();
        }
        
        // 2. 验证 Token
        if (string.IsNullOrEmpty(token) || !ValidateToken(token, out var principal))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized");
            return;
        }
        
        // 3. 将用户信息注入 WebSocket 上下文
        context.User = principal;
        
        // 4. 升级连接
        await _webSocketHandler.HandleConnectionAsync(webSocket, context);
    }
    
    private bool ValidateToken(string token, out ClaimsPrincipal? principal)
    {
        try
        {
            principal = _tokenService.ValidateJwt(token);
            return principal is not null;
        }
        catch
        {
            principal = null;
            return false;
        }
    }
}

// Program.cs 配置
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromMinutes(2),
    AllowedOrigins = { "https://app.insight.com" }
});

app.UseMiddleware<WebSocketAuthenticationMiddleware>();
```
```csharp
// WebSocket 中间件集成 MediatR
public class WebSocketMediatRMiddleware
{
    public async Task HandleWebSocketAsync(WebSocket webSocket)
    {
        while (webSocket.State == WebSocketState.Open)
        {
            var message = await ReceiveMessageAsync(webSocket);
            
            if (message is not null)
            {
                // 通过 MediatR 处理
                var result = await _mediator.Send(message);
                
                await SendMessageAsync(webSocket, result);
            }
        }
    }
}

// 实时事件推送
public class RealTimeNotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;
    
    public async Task NotifySecurityLevelChangedAsync(SecurityLevel level)
    {
        await _hubContext.Clients.All.SendAsync("SecurityLevelChanged", level);
    }
}
```

---

## 24. 多租户隔离方案

### 24.1 隔离级别

| 级别 | 架构 | 适用场景 |
|------|------|----------|
| Schema 隔离 | 每个租户独立 Schema | 高安全要求 |
| 行级隔离 | 租户 ID 列过滤 | 中等安全要求 |
| 数据库隔离 | 独立数据库 | 完全隔离 |

本系统推荐：**行级隔离为主**

### 24.2 行级隔离实现

```csharp
// 自动注入租户过滤
public class TenantFilter : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var tenantId = context.User.GetTenantId();
        
        // 将租户 ID 注入 DI 容器
        using (var scope = _serviceProvider.CreateScope())
        {
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.TenantId = tenantId;
            
            await next(context);
        }
    }
}

// Repository 自动过滤
public class TenantRepository<T> : ITenantRepository<T> where T : class, ITenantEntity
{
    public async Task<T?> GetByIdAsync(Guid id)
    {
        var tenantId = _tenantContext.TenantId;
        
        return await _dbContext.Set<T>()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId);
    }
}
```

### 24.3 Schema 隔离实现

EF Core 不支持运行时动态切换 Schema，需使用工厂模式：

```csharp
// 租户感知的 DbContext 工厂
public class TenantDbContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ITenantContext _tenantContext;
    
    public TenantDbContextFactory(IServiceProvider serviceProvider, ITenantContext tenantContext)
    {
        _serviceProvider = serviceProvider;
        _tenantContext = tenantContext;
    }
    
    public AppDbContext CreateDbContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var baseConnection = _configuration.GetConnectionString("DefaultConnection");
        var tenantSchema = GetTenantSchema(_tenantContext.TenantId);
        optionsBuilder.UseSqlServer(baseConnection, sql =>
        {
            sql.CommandTimeout(30);
        });
        return new AppDbContext(optionsBuilder.Options, tenantSchema);
    }

    private string GetTenantSchema(Guid tenantId)
    {
        return _configuration.GetSection("MultiTenant:TenantSchemas")[tenantId.ToString()] ?? "dbo";
    }
}

public class AppDbContext : DbContext
{
    private readonly string _tenantSchema;

    public AppDbContext(DbContextOptions<AppDbContext> options, string tenantSchema)
        : base(options)
    {
        _tenantSchema = tenantSchema;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(_tenantSchema);
        base.OnModelCreating(modelBuilder);
    }
}

// 租户感知的 Repository
public class TenantRepository<T> : ITenantRepository<T> where T : class, ITenantEntity
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly ITenantContext _tenantContext;
    
    public TenantRepository(IDbContextFactory<AppDbContext> contextFactory, ITenantContext tenantContext)
    {
        _contextFactory = contextFactory;
        _tenantContext = tenantContext;
    }
    
    public async Task<T?> GetByIdAsync(Guid id)
    {
        using var context = _contextFactory.CreateDbContext();
        
        return await context.Set<T>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == _tenantContext.TenantId);
    }
}
```

#### Schema 隔离配置

```json
// appsettings.json - 多 Schema 配置
{
  "MultiTenant": {
    "IsolationMode": "Schema",
    "TenantSchemas": {
      "tenant-001": "Tenant001",
      "tenant-002": "Tenant002"
    }
  }
}

// 数据库初始化脚本
CREATE DATABASE Insight;
GO

USE Insight;
GO

-- 为每个租户创建 Schema
CREATE SCHEMA Tenant001;
CREATE SCHEMA Tenant002;

-- 租户表
CREATE TABLE Tenant001.Licenses (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    LicenseKey NVARCHAR(MAX) NOT NULL,
    TenantId UNIQUEIDENTIFIER DEFAULT 'tenant-001'
);

CREATE TABLE Tenant002.Licenses (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    LicenseKey NVARCHAR(MAX) NOT NULL,
    TenantId UNIQUEIDENTIFIER DEFAULT 'tenant-002'
);
```

### 24.4 多租户与审计日志关系

#### 24.4.1 审计日志存储策略

| 隔离模式 | 审计日志存储 | 跨租户查询 |
|----------|--------------|-------------|
| 行级隔离 | 同一表，按 TenantId 过滤 | 需管理员权限 |
| Schema 隔离 | 不同 Schema | 需切换 Schema |
| 数据库隔离 | 不同数据库 | 需连接不同 DB |

系统级操作允许 `TenantId` 为 NULL，用于记录无租户上下文的全局行为；租户查询默认排除 NULL，只有平台管理员在跨租户查询时才允许读取 NULL 记录，避免系统级操作泄露到租户视角。

#### 24.4.2 租户感知的审计日志

```csharp
// 审计日志实体（包含租户信息）
public class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    // 租户标识（行级隔离必需）
    public Guid? TenantId { get; set; }
    
    // 操作信息
    public string Action { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? IpAddress { get; set; }
    
    // ... 其他字段
}

// 审计日志 Repository（自动注入租户过滤）
public class TenantAuditRepository : ITenantAuditRepository
{
    private readonly ITenantContext _tenantContext;
    
    public async Task<IEnumerable<AuditEntry>> QueryAsync(AuditQuerySpec spec)
    {
        using var context = _contextFactory.CreateDbContext();
        
        var query = context.AuditLogs
            .Where(a => a.TenantId == _tenantContext.TenantId);  // 自动过滤
        
        // 其他查询条件...
        
        return await query.ToListAsync();
    }
}

// 跨租户审计查询（仅管理员可用）
[RequirePermission("audit.view_all")]
public async Task<IEnumerable<AuditEntry>> QueryAllTenantsAsync(AuditQuerySpec spec)
{
    // 管理员可查询所有租户
    return await _auditRepo.QueryWithoutTenantFilterAsync(spec);
}
```

#### 24.4.3 审计日志隔离验证

```csharp
// 验证租户隔离
public class AuditIsolationValidator
{
    public void ValidateIsolation(Guid userTenantId, AuditEntry entry)
    {
        // 租户用户只能查看本租户日志
        if (entry.TenantId != userTenantId)
        {
            throw new ForbiddenException("无权访问其他租户的审计日志");
        }
    }
}
```

---

## 25. SDK 与客户端生成策略

### 25.1 OpenAPI 规范生成

```csharp
// 生成 OpenAPI 文档
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "Insight API";
    config.Version = "v1";
    config.Description = "Insight 业务中枢系统 API";
    
    // 安全定义
    config.AddSecurity("Bearer", new OpenApiSecurityScheme
    {
        Type = OpenApiSecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "JWT Authorization header using the Bearer scheme."
    });
});
```

### 25.2 客户端 SDK 生成

```yaml
# NSwag CLI 配置
runtime: WinX64
language: CSharp
generateClientClasses: true
generateClientInterfaces: true
clientBaseClass: ApiClientBase
namespace: Insight.Client
output: ../Insight.Client/Generated.cs
```

```csharp
// 自动生成的客户端
public partial class InsightClient : IDisposable
{
    public async Task<SystemStatusDto> GetSystemStatusAsync()
    {
        var response = await _httpClient.GetAsync("api/v1/system/status");
        return await response.ReadAsAsync<SystemStatusDto>();
    }
    
    public async Task LockSystemAsync(LockSystemRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("api/v1/system/lock", request);
        response.EnsureSuccessStatusCode();
    }
}
```

### 25.3 SDK 版本发布策略

#### 25.3.1 版本映射规则

SDK 版本与 API 版本采用 Semantic Versioning 规范映射：

| API 版本 | SDK 版本 | 变更类型 | 示例 |
|----------|----------|----------|------|
| v1.x | 1.x.y | 初始版本 | API v1.0 → SDK 1.0.0 |
| v1.1 | 1.1.y | 向后兼容的新功能 | SDK 1.1.0 |
| v1.2 | 1.2.y | 向后兼容的新功能 | SDK 1.2.0 |
| v2.0 | 2.0.0 | 破坏性变更 | SDK 2.0.0 |
| v2.1 | 2.1.y | 向后兼容 | SDK 2.1.0 |

#### 25.3.2 客户端升级路径

```csharp
// SDK 升级检查
public class SdkVersionChecker
{
    public async Task<bool> IsUpgradeRequiredAsync(string currentVersion, string targetApiVersion)
    {
        var requiredSdkVersion = GetRequiredSdkVersion(targetApiVersion);
        
        return CompareVersions(currentVersion, requiredSdkVersion) < 0;
    }
    
    private string GetRequiredSdkVersion(string apiVersion)
    {
        return apiVersion switch
        {
            "v1.0" => "1.0.0",
            "v1.1" => "1.1.0",
            "v1.2" => "1.2.0",
            "v2.0" => "2.0.0",
            "v2.1" => "2.1.0",
            _ => "2.1.0"  // 默认最新
        };
    }
}
```

#### 25.3.3 发布流水线

```yaml
# azure-pipelines-sdk.yml
- stage: PublishSDK
  jobs:
    - job: PublishNuGet
      steps:
        # C# SDK
        - task: DotNetCoreCLI@2
          inputs:
            command: 'pack'
            packagesToPack: 'src/Insight.Client/**/*.csproj'
            versioningScheme: 'byPrereleaseTag'
            
        - task: DotNetCoreCLI@2
          inputs:
            command: 'push'
            packagesToPush: '$(Build.ArtifactStagingDirectory)/*.nupkg'
            
        # TypeScript SDK
        - script: |
            npm version ${{ variables.SDK_VERSION }}
            npm publish
          displayName: Publish npm package
          
        # Python SDK
        - script: |
            python -m build
            twine upload dist/*
          displayName: Publish Python package
```

#### 25.3.4 客户端兼容性矩阵

| SDK 版本 | 支持的 API 版本 | 建议升级 |
|----------|-----------------|----------|
| 1.0.x | v1.0 | 稳定版客户 |
| 1.1.x | v1.0, v1.1 | 常规升级 |
| 1.2.x | v1.0, v1.1, v1.2 | 推荐升级 |
| 2.0.x | v2.0 | 需评估破坏性变更 |
| 2.1.x | v2.0, v2.1 | 推荐升级 |

---

## 26. 性能基准测试

### 26.1 基准测试场景

| 场景 | 目标指标 | 验收标准 |
|------|----------|----------|
| 单次授权验证 | P50 < 50ms, P99 < 200ms | 10000 QPS |
| 系统状态查询 | P50 < 100ms, P99 < 500ms | 5000 QPS |
| 系统锁定操作 | P50 < 200ms, P99 < 1000ms | 100 QPS |
| 审计日志写入 | P50 < 20ms, P99 < 100ms | 10000 QPS |

### 26.2 k6 测试脚本

```javascript
// k6-performance-test.js
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
    stages: [
        { duration: '2m', target: 100 },   // 预热
        { duration: '5m', target: 1000 },  // 升压
        { duration: '10m', target: 1000 },  // 持续
        { duration: '2m', target: 0 },     // 降压
    ],
    thresholds: {
        http_req_duration: ['p(95)<500'],  // P95 < 500ms
        http_req_failed: ['rate<0.01'],     // 错误率 < 1%
    },
};

export default function () {
    const statusUrl = 'https://api.insight.com/api/v1/system/status';
    const lockUrl = 'https://api.insight.com/api/v1/system/lock';
    
    const params = {
        headers: {
            'Authorization': `Bearer ${__ENV.TOKEN}`,
            'Content-Type': 'application/json',
        },
    };
    
    const lockPayload = JSON.stringify({
        reason: 'benchmark',
        userId: 'perf-test'
    });
    
    const responses = http.batch([
        ['GET', statusUrl, null, params],
        ['POST', lockUrl, lockPayload, params]
    ]);
    
    check(responses[0], {
        'status query ok': (r) => r.status === 200,
        'status query < 500ms': (r) => r.timings.duration < 500,
    });
    
    check(responses[1], {
        'lock request ok': (r) => r.status === 200 || r.status === 201,
        'lock request < 1000ms': (r) => r.timings.duration < 1000,
    });
    
    sleep(1);
}
```

写操作基准测试需在专用测试环境或具备自动回滚策略的环境中执行，保证频繁写入不会影响真实业务状态。

### 26.3 性能回归检测

```yaml
# azure-pipelines-performance.yml
- stage: PerformanceTest
  jobs:
    - job: K6LoadTest
      steps:
        - script: k6 run k6-performance-test.js
          displayName: Run k6 Performance Test
          env:
            TOKEN: $(API_TOKEN)
            
        - script: |
            # 解析结果并与基准比较
            RESULT=$(cat summary.json | jq -r '.metrics.http_req_duration.values["p(95)"]')
            BASELINE=500
            
            if (( $(echo "$RESULT > $BASELINE" | bc -l) )); then
              echo "##vso[task.logissue type=error]性能回归: P95 ${RESULT}ms 超过基准 ${BASELINE}ms"
              exit 1
            fi
          displayName: Check Performance Regression
```

---

## 27. 优化优先级路线图（更新）

### P0 — 必须立即修复（影响正确性与安全性）

| 编号 | 优化项 | 关键原因 |
|---|---|---|
| P0-1 | Controller 不包含任何业务逻辑 | 安全规则散落无法审计 |
| P0-2 | Service 不直接依赖 DbContext | 测试不可替换，事务边界混乱 |
| P0-3 | 全局异常中间件统一处理所有异常 | 避免敏感信息泄露到 HTTP 响应 |
| P0-4 | 所有写操作通过 UnitOfWork 管理事务 | 防止数据不一致 |
| P0-5 | 审计日志异步化，不阻塞主请求 | 防止日志写入影响业务响应时间 |
| P0-6 | 敏感数据加密存储 | 防止数据泄露 |
| P0-7 | 文件完整性基线建立 | 检测篡改攻击 |
| P0-8 | 全链路日志脱敏 | 防止敏感信息泄露 |

### P1 — 应在首个迭代完成（影响性能与稳定性）

| 编号 | 优化项 | 关键原因 |
|---|---|---|
| P1-1 | 添加必要的数据库索引 | 审计日志表写入量大，无索引查询极慢 |
| P1-2 | 安全等级 + 授权状态 MemoryCache | 每请求读 DB 成本高 |
| P1-3 | 无依赖查询改为并行 Task.WhenAll | 系统状态接口响应时间减半 |
| P1-4 | 健康检查端点分 liveness / readiness | Kubernetes 部署必须区分 |
| P1-5 | 外部 HTTP 依赖添加熔断器 | 授权服务器不稳定时不应影响本地业务 |
| P1-6 | **添加测试策略（≥80%覆盖率）** | G-01 |
| P1-7 | **添加 API 版本管理** | G-02 |
| P1-8 | **添加系统初始化检查** | G-03 |
| P1-9 | **添加配置管理方案** | G-04 |

### P2 — 第二迭代完成（影响可扩展性）

| 编号 | 优化项 | 关键原因 |
|---|---|---|
| P2-1 | 审计日志归档（定时迁移旧数据） | 防止主表无限膨胀 |
| P2-2 | 游标分页替代 OFFSET 分页 | 深分页查询性能 O(N) → O(1) |
| P2-3 | Repository 禁止暴露 IQueryable | 防止查询逻辑逃逸 DAL |
| P2-4 | TTL 抖动防缓存雪崩 | 避免批量缓存同时过期 |
| P2-5 | 热点 Key 单请求重建锁 | 防止缓存击穿并发冲击 DB |
| P2-6 | **添加分布式追踪（OpenTelemetry）** | G-05 |
| P2-7 | **添加消息队列集成（RabbitMQ）** | G-06 |
| P2-8 | **完善缓存失效策略（L1+L2+BloomFilter）** | G-07 |
| P2-9 | **添加数据库迁移策略** | G-08 |
| P2-10 | **添加并发控制方案（RedLock）** | G-09 |
| P2-11 | **添加 IP 级别限流** | G-10 |

### P3 — 按需实施（影响高可用与规模化）

| 编号 | 优化项 | 关键原因 |
|---|---|---|
| P3-1 | 读写分离（主库写，只读副本读） | 查询密集型场景扩展性 |
| P3-2 | Redis 分布式限流（替换 MemoryCache） | 多实例部署时限流准确性 |
| P3-3 | 计划内硬件迁移流程 API | 避免每次换机器都需人工恢复 |
| P3-4 | 响应压缩（Brotli / Gzip） | 减少带宽，加快 API 响应 |
| P3-5 | 输出缓存（只读端点） | 降低高频轮询的 DB 压力 |
| P3-6 | **GraphQL / WebSocket 管道适配** | G-11 |
| P3-7 | **多租户隔离级别** | G-12 |
| P3-8 | **SDK / 客户端生成策略** | G-13 |
| P3-9 | **性能基准测试规范** | G-14 |

---

---

## 附录 A：部署拓扑图【v3.3 新增】

```
外部流量入口
      │
      ▼
┌─────────────────────────────────────────────────────────┐
│  Nginx（反向代理 + IP 限流 + TLS 终止）                  │
│  • limit_req_zone 10r/s per IP                          │
│  • ssl_protocols TLSv1.2 TLSv1.3                        │
│  • 端口 443 监听，80 重定向到 443                         │
└──────────────────────────┬──────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────┐
│  API Gateway（Azure APIM / Kong）                        │
│  • JWT 签名验证（第一道认证）                             │
│  • URL 路由：/api/v1/ → 实例组                           │
│  • 用户维度限流                                          │
└──────────┬─────────────────────────────┬────────────────┘
           │                             │
           ▼                             ▼
┌─────────────────────┐   ┌─────────────────────────────┐
│  ASP.NET Core 实例1  │   │  ASP.NET Core 实例2          │
│  （MediatR 8层管道） │   │  （MediatR 8层管道）          │
│  端口 8080           │   │  端口 8080                   │
└──────────┬──────────┘   └──────────────┬──────────────┘
           │                             │
           └──────────────┬──────────────┘
                          │
           ┌──────────────┼──────────────────────┐
           ▼              ▼                       ▼
┌─────────────────┐  ┌───────────────────┐  ┌────────────────────┐
│ SQL Server      │  │ Redis Cluster     │  │ RabbitMQ           │
│ Always On AG    │  │ • L2 缓存          │  │ • 审计 Outbox 消费  │
│ 主库（写）       │  │ • 分布式锁 RedLock │  │ • 事件总线          │
│ 只读副本（读）   │  │ • JWT 黑名单      │  │ • 死信队列          │
└────────┬────────┘  │ • Feature Flags   │  └────────────────────┘
         │           └───────────────────┘
         ▼
┌─────────────────────────────────────────────────────────┐
│  Azure Key Vault + Azure HSM（FIPS 140-2 Level 3）       │
│  VNet 集成，不走公网                                      │
└─────────────────────────────────────────────────────────┘

网络边界：
• DMZ 区：Nginx、API Gateway
• 内网区：ASP.NET Core 实例、SQL Server、Redis、RabbitMQ
• 密钥区：Azure Key Vault / HSM（通过 VNet Service Endpoint 访问）
• 安全组规则：内网只允许来自 API Gateway 的 8080 端口流量
```

---

## 附录 B：区块链审计锚定降级方案【v3.3 新增】

> 原文档第 10.9 节直接给出区块链锚定实现，但未评估可行性。区块链锚定实现复杂度极高（Gas 费用、链拥堵处理、私钥管理、节点可用性），建议按以下优先级实施：

### B.1 优先方案：RFC 3161 时间戳服务（推荐）

RFC 3161 是国际标准的可信时间戳协议，由权威 TSA（时间戳机构）签发，具有法律效力，实现成本远低于区块链方案。

```csharp
public class Rfc3161TimestampService : IAuditAnchorService
{
    private readonly HttpClient _tsaClient;
    private readonly Uri _tsaUri = new("http://timestamp.digicert.com"); // 示例 TSA（中国大陆监管环境需替换为合规 TSA）

    public async Task<TimestampToken> AnchorAsync(string auditHash, CancellationToken ct)
    {
        // 1. 构建时间戳请求
        var request = new Rfc3161TimestampRequest(
            hash: Convert.FromHexString(auditHash),
            hashAlgorithm: HashAlgorithmName.SHA256,
            requestSignerCertificates: true);

        // 2. 发送到 TSA
        var response = await _tsaClient.PostAsync(
            _tsaUri,
            new ByteArrayContent(request.Encode()) { Headers = { ContentType = new("application/timestamp-query") } },
            ct);

        // 3. 解析并存储时间戳令牌（TSA 签名，可独立验证）
        var token = Rfc3161TimestampToken.TryDecode(
            await response.Content.ReadAsByteArrayAsync(ct), out var t) ? t : throw new InvalidOperationException("TSA 响应无效");

        return token;
    }
}
```

### B.2 备选方案：HSM 签名 + 哈希周期汇总

如果不依赖外部 TSA，可用 HSM 对每小时的审计日志根哈希进行签名，并将签名存储在只读 WORM 存储中，达到类似的防篡改效果，无需区块链。

### B.3 区块链方案（按需评估后实施）

如业务确实需要多方见证的不可抵赖证明，建议联系合规团队评估以下内容后再实施：

| 评估项 | 需确认内容 |
|--------|-----------|
| 链的选择 | 公链（以太坊/Bitcoin）vs. 联盟链（Hyperledger）|
| 费用预算 | Gas 费用、交易确认时间 SLA |
| 故障处理 | 链拥堵时锚定失败的降级策略 |
| 私钥管理 | 锚定账户私钥的 HSM 保护方案 |
| 合规验证 | 监管机构是否认可该链的证明效力 |

---
