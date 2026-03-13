# 许可证与系统保护治理说明

## 1. 许可证边界

系统内置的基础管理能力不应被商业许可证拦截，否则会导致没有业务许可证时，连用户、角色、权限都无法维护。当前实现已按权限前缀豁免以下基础能力：

- `users.*`
- `roles.*`
- `permissions.*`

如果后续还有其它平台级基础模块，也应加入 `LicenseEntitlement:ExemptPermissionPrefixes` 或 `LicenseEntitlement:ExemptPermissions`，而不是把它们混进业务许可证范围。

## 2. 公钥放置位置与许可证生成

公钥只用于验签，允许随系统部署，但不建议直接硬编码到仓库配置。当前推荐顺序如下：

1. 在离线签发环境生成 RSA 密钥对，私钥只保留在签发端。
2. 将公钥以 PEM 文件形式部署到服务器本地安全目录。
3. 通过 `LicenseCertificate:PublicKeyPemFilePath` 配置该 PEM 文件路径。
4. 激活时提交 `CertificatePayload` 与 `CertificateSignature`，服务端只验签，不保存私钥。

典型签发载荷至少应包含：

- `licenseKey`
- `expiresAtUtc`
- `modules`
- `features`
- `maxNodes`
- `maxDailyRequests`
- `maxConcurrentSessions`

现有服务端激活逻辑会把签名载荷声明映射为许可证限制项，并校验 `licenseKey` 一致性。

仓库已提供离线签发工具项目：

- `dotnet run --project scripts/security/Insight.LicenseSigner/Insight.LicenseSigner.csproj -- generate-keypair --private-key-out ./private.pem --public-key-out ./public.pem`
- `dotnet run --project scripts/security/Insight.LicenseSigner/Insight.LicenseSigner.csproj -- sign --private-key ./private.pem --license-key LIC-001 --expires-at 2026-12-31T00:00:00Z --modules departments,audits --features departments.read,departments.write --max-nodes 3 --max-daily-requests 50000 --max-concurrent-sessions 300 --output ./signed-license.json`

生成结果会输出：

- `certificatePayload`
- `certificateSignature`

可直接用于激活接口。

## 3. 如何启用许可证验证

在生产环境建议至少开启以下配置：

```json
{
  "LicenseCertificate": {
    "Enabled": true,
    "RequireSignedCertificate": true,
    "PublicKeyPemFilePath": "C:/secure/insight/license-public.pem"
  },
  "LicenseEntitlement": {
    "ExemptPermissionPrefixes": ["users", "roles", "permissions"],
    "ExemptPermissions": []
  }
}
```

启用后逻辑为：

1. 激活接口验签。
2. 请求进入 MediatR 管道时按权限点做许可证授权能力校验。
3. 内置基础权限直接放行，业务权限按许可证模块、功能、并发会话、日配额限制处理。

## 4. 硬件管理、防入侵、看门狗现状评估

当前架构方向基本正确，但安全有效性仍然不足，不能把它视为“完整防入侵方案”。

已经接好的链路：

- `HardwareGuardBehavior` 在请求期执行硬件保护拦截。
- `HardwareWatchdogWorker` 在后台定时轮询。
- `FileIntegrityBaseline` 在启动期做文件完整性校验。
- `ISystemProtectionStateStore` 会把系统切换到只读降级或紧急锁定模式。

当前关键不足：

- 现在已补上基线文件持久化与组件级比对，但仍然基于本机 WMI 采集，跨平台能力不足。
- `ISystemProtectionStateStore` 当前是内存实现，服务重启后保护状态会丢失。
- 文件完整性校验只在启动阶段执行，不覆盖运行时篡改。
- 硬件检测仅实现了 Windows WMI，跨平台部署能力不足。

当前硬件完整性策略：

- 首次部署时若基线文件不存在，可按 `HardwareIntegrity:AutoInitializeBaseline=true` 自动建立基线。
- CPU、主板、存储、系统 UUID 变化判定为关键变化。
- 固件、操作系统版本变化判定为环境级变化。
- 网卡 MAC 变化判定为低风险变化。
- 单个关键变化进入 `Compromised`，多个关键变化进入 `Critical`。

## 5. 如何启用自动保护

当前自动逻辑已经存在，但是否“合理”取决于你是否接受它只是保护骨架而不是最终版。

建议启用方式：

```json
{
  "HardwareIntegrity": {
    "BaselineFilePath": "hardware-baseline.json",
    "AutoInitializeBaseline": true
  },
  "HardwareWatchdog": {
    "Enabled": true,
    "IntervalSeconds": 60,
    "MissedHeartbeatThreshold": 2
  },
  "FileIntegrityBaseline": {
    "Enabled": true,
    "FailStartupOnIntegrityViolation": true,
    "BaselineFilePath": "integrity-baseline.json"
  }
}
```

但要明确：

- 目前看门狗自动运行是合理的。
- 目前“自动判定入侵”还不充分，因为核心完整性判定尚未真正实现。
- 在补齐硬件基线比对、运行期文件校验、持久化保护状态之前，这套机制更适合作为告警与降级框架，而不是最终安全闭环。