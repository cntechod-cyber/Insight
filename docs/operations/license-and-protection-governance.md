# 许可证与系统保护治理说明

## 1. 许可证边界

系统内置的基础管理能力不应被商业许可证拦截，否则会导致没有业务许可证时，连用户、角色、权限都无法维护。当前实现已按权限前缀豁免以下基础能力：

- `users.*`
- `roles.*`
- `permissions.*`

如果后续还有其它平台级基础模块，也应加入 `LicenseEntitlement:ExemptPermissionPrefixes` 或 `LicenseEntitlement:ExemptPermissions`，而不是把它们混进业务许可证范围。

## 2. 公钥放置位置、加密令牌与许可证生成

公钥只用于验签，允许随系统部署，但不建议直接硬编码到仓库配置。当前推荐顺序如下：

1. 在离线签发环境生成 RSA 密钥对，私钥只保留在签发端。
2. 将公钥以 PEM 文件形式部署到服务器本地安全目录。
3. 通过 `LicenseCertificate:PublicKeyPemFilePath` 配置该 PEM 文件路径。
4. 开发商签发服务使用业务系统的许可证解密公钥，把签名包封装成加密 `LicenseToken`。
5. 业务系统使用本地安全目录中的许可证解密私钥解开令牌，再执行证书验签，不保存签发私钥。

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

当前推荐的在线链路如下：

1. 开发商签发服务使用签发私钥生成 `certificatePayload` 与 `certificateSignature`。
2. 签发服务再使用业务系统的许可证解密公钥，把签名包封装为加密 `LicenseToken`。
3. 业务系统通过 `LicenseTokenProtection:PrivateKeyPemFilePath` 读取本地私钥解开令牌。
4. 解密后的签名包交给 `LicenseCertificate` 公钥验签逻辑校验完整性与来源。

需要明确区分两个概念：

- `licenseKey`：许可证编号，也就是页面里常写的“授权码”。它只是许可证标识，不是完整许可证文件。
- `signed-license.json`：历史兼容格式的签名包，至少包含 `certificatePayload` 与 `certificateSignature`。
- `LicenseToken`：当前推荐的正式许可证载体，是对签名包进行再次加密后的令牌，浏览器端不能直接读出内容。

也就是说，当前业务许可证激活本质上是“导入加密许可证令牌，由服务端解密后完成验签激活”，不是只录入一个字符串。

## 3. 如何启用许可证验证

在生产环境建议至少开启以下配置：

```json
{
  "LicenseCertificate": {
    "Enabled": true,
    "RequireSignedCertificate": true,
    "PublicKeyPemFilePath": "C:/secure/insight/license-public.pem"
  },
  "LicenseTokenProtection": {
    "AllowLegacyPlainTextToken": false,
    "PrivateKeyPemFilePath": "C:/secure/insight/license-token-private.pem"
  },
  "ExternalLicenseAuthority": {
    "BaseUrl": "https://issuer.company.local/",
    "IssueApiKey": "CHANGE-ME-ISSUE-KEY",
    "HeartbeatApiKey": "CHANGE-ME"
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
- `HardwareProtectionSettings` 支持对硬件保护、运行期完整性校验、看门狗阈值进行动态覆盖。
- `ISystemProtectionStateStore` 会把系统切换到只读降级或紧急锁定模式。

当前关键不足：

- 现在已补上基线文件持久化与组件级比对，并增加跨平台回退检测器，但非 Windows 环境的采集精度仍弱于 WMI 实现。
- 系统保护当前状态与模式切换历史已落库，但系统恢复后的自动处置审计仍建议继续补充更细粒度事件视图。
- 运行期文件完整性校验已接入硬件保护行为和手工巡检接口，但目前仍按请求触发，不是独立后台巡检器。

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
- 当前已具备硬件基线比对、保护状态持久化、保护模式历史查询与基线重建入口，但运行期文件完整性校验与跨平台采集仍未补齐。
- 因此这套机制现在可以作为可用的告警、降级与锁定框架投入受控环境，但距离最终安全闭环仍有差距。

## 6. 当前接口与页面可用性

当前与许可证、硬件、系统保护直接相关的入口已经具备：

- `GET /api/v1/licenses/server/status`：查询服务器硬件状态与完整性结果。
- `GET /api/v1/licenses/server/hardware-fingerprint`：查询当前硬件指纹。
- `GET /api/v1/licenses/server/baseline`：查询当前硬件基线快照。
- `POST /api/v1/licenses/server/baseline/rebuild`：按管理员请求重建硬件基线。
- `POST /api/v1/licenses/activate`：提交加密 `LicenseToken` 或兼容签名包完成激活。
- `POST /api/v1/licenses/token/inspect`：由服务端解密并预览 `LicenseToken` 内容。
- `POST /api/v1/licenses/issue-online`：业务系统代理调用开发商签发服务，在线生成许可证并可自动激活。
- `GET /api/v1/system/protection-mode`：查询当前保护模式。
- `GET /api/v1/system/protection-history`：查询最近保护模式切换历史。
- `GET /api/v1/system/hardware-protection-settings`：查询当前硬件保护动态设置。
- `POST /api/v1/system/hardware-protection-settings`：更新当前硬件保护动态设置。
- `GET /api/v1/system/file-integrity/status`：执行一次运行期文件完整性巡检并返回结果。
- `POST /api/v1/system/emergency-lock|degrade-readonly|recovery-mode|rollback|normal-mode`：切换保护模式。

页面入口已对齐：

- `Licenses` 页面支持在线签发、服务端预览加密 `LicenseToken`、导入兼容 `signed-license.json`、查询许可证、执行许可证状态治理操作。
- `Systems` 页面支持查询系统状态、看门狗状态、查询保护模式、切换保护模式、查看保护模式历史、执行匿名紧急恢复、加载/保存硬件保护设置、执行运行期文件完整性巡检、查看硬件状态/指纹/基线。