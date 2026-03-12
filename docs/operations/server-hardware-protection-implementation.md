# 服务端硬件保护改进 - 实现完成

## 问题澄清与需求分析

**用户需求**：
- ✅ **服务端硬件检测** - 检查 Insight 服务部署的服务器是否被入侵或硬件破坏
- ✅ **许可证绑定** - 许可证需要绑定到特定服务器的硬件指纹
- ❌ **无客户端硬件采集** - 不需要采集用户客户端的硬件信息
- ✅ **查询接口** - 提供接口查询服务器硬件状态、硬件指纹等信息

**架构转变**：
```
之前设计 ❌（错误理解）
  ├─ 采集客户端硬件信息
  ├─ 验证客户端硬件真实性
  └─ 防止许可证在客户端转移

正确设计 ✅（业界标准做法）
  ├─ 采集服务器硬件信息
  ├─ 许可证绑定到服务器硬件指纹
  ├─ 后续请求验证服务器硬件状态
  └─ 检测服务器是否被破坏或入侵
```

---

## 实现内容

### 1. 新增文件

#### 接口定义
- **`IServerHardwareDetector.cs`** - 服务器硬件检测接口
  - `CaptureHardwareStateAsync()` - 采集服务器硬件状态
  - `ComputeServerFingerprint()` - 计算硬件指纹（6位十六进制）
  - `VerifyHardwareIntegrity()` - 验证硬件完整性

- **`ServerHardwareSnapshot.cs`** - 服务器硬件状态快照
  - CPU 信息、主板序列号、硬盘 SN、网卡 MAC、OS 版本、系统 UUID、固件版本
  - 硬件指纹和组件哈希值

- **`ServerHardwareIntegrityResult.cs`** - 硬件验证结果
  - 硬件状态（Intact/Compromised/Critical）
  - 改变的组件列表
  - 风险等级和诊断信息

#### 查询接口
- **`GetServerHardwareStatusQuery.cs`** - 获取服务器硬件状态查询
- **`ServerHardwareStatusDto.cs`** - 硬件状态 DTO（返回给前端的信息）

#### 实现类
- **`WindowsServerHardwareDetector.cs`** - Windows 服务器硬件检测
  - 使用 WMI 采集硬件信息
  - SHA256 计算指纹（取前 6 位）
  - 支持多个 OS 和硬件变化检测

- **`GetServerHardwareStatusQueryHandler.cs`** - 硬件状态查询处理器

### 2. 修改文件

#### Behavior 改进
- **`HardwareGuardBehavior.cs`** ✅ 已改进
  - 验证许可证绑定的服务器硬件指纹是否匹配
  - 调用硬件检测器采集当前服务器硬件
  - 检测服务器硬件是否被破坏或入侵
  - 如果硬件异常，拒绝请求并记录详细日志

#### 数据模型
- **`License.cs`** ✅ 已更新
  - ❌ 删除: `HardwareFingerprint`（用户硬件）
  - ✅ 新增: `ServerHardwareFingerprint`（服务器硬件）
  - ✅ 新增: `ServerHardwareVerifiedAt`（硬件验证时间）

#### 命令和处理器
- **`ActivateLicenseCommand.cs`** ✅ 已更新
  - 说明更新：将 HardwareFingerprint 解释为服务器硬件指纹
  - 用于绑定许可证到特定服务器

- **`ActivateLicenseCommandHandler.cs`** ✅ 已更新
  - 使用 `ServerHardwareFingerprint` 而非 `HardwareFingerprint`
  - 验证许可证不能绑定到不同的服务器
  - 记录硬件验证时间

---

## 工作流程

### 激活流程

```
1. 管理员发送激活请求
   ├─ 包含：授权码 + 服务器硬件指纹（6位，如 "A1B2C3"）
   
2. HardwareGuardBehavior 拦截
   ├─ 验证格式
   └─ 调用 IServerHardwareDetector 采集当前硬件
   
3. ActivateLicenseCommandHandler 处理
   ├─ 保存 ServerHardwareFingerprint = "A1B2C3"
   ├─ 保存 ServerHardwareVerifiedAt = 当前时间
   └─ 许可证激活成功
   
4. 返回激活结果
   └─ 包含：许可证 ID、状态、服务器指纹
```

### 后续验证流程

```
1. 任何需要硬件保护的操作（如查询许可证）
   └─ Request 实现 IHardwareGuardedRequest
   
2. HardwareGuardBehavior 拦截
   ├─ 从许可证中读取 ServerHardwareFingerprint（激活时存储的）
   ├─ 采集当前服务器硬件
   ├─ 计算当前指纹
   └─ 对比：当前硬件 vs 许可证绑定的硬件
   
3. 检验结果
   ├─ ✅ 指纹匹配 + 硬件完整 → 请求继续
   ├─ ❌ 指纹不匹配 → 拒绝（许可证绑定到不同服务器）
   ├─ ⚠️ 硬件异常 → 拒绝（服务器可能被破坏或入侵）
   └─ 🚨 硬件严重受损 → 拒绝（危险状态）
```

---

## 核心逻辑：硬件完整性检测

### 采集的硬件信息

| 信息 | 来源 | 重要性 | 变化意味着 |
|-----|------|--------|-----------|
| **CPU 信息** | WMI Win32_Processor | 关键 | CPU 升级/降级 |
| **主板 SN** | WMI Win32_BaseBoard | 关键 | 主板更换 |
| **硬盘 SN** | WMI Win32_DiskDrive | 关键 | 存储设备更换 |
| **系统 UUID** | WMI Win32_ComputerSystemProduct | 关键 | 系统克隆/重装 |
| **OS 版本** | WMI Win32_OperatingSystem | 高 | OS 降级/升级 |
| **网卡 MAC** | WMI Win32_NetworkAdapterConfiguration | 中 | 网卡更换/重配置 |
| **固件版本** | WMI Win32_BIOS | 中 | BIOS 更新 |

### 硬件指纹计算

```csharp
// 核心组件（用于指纹计算）
fingerprint_input = MotherboardSerial | StorageDeviceSerial | SystemUuid

// 指纹生成
full_hash = SHA256(fingerprint_input)
fingerprint = first_6_chars(full_hash)  // 如 "A1B2C3"
```

### 风险等级判定

```
不同组件变化的风险程度：

| 变化组件 | 风险等级 | 说明 |
|---------|---------|------|
| 无变化 | Safe | 硬件完全一致 |
| 网卡 MAC | Low | 可能是网络重配置 |
| OS Version | Medium | 系统被降级或重装 |
| CPU/主板/硬盘 | High | 关键硬件被替换 |
| UUID + 多组件 | Critical | 系统被严重篡改或克隆 |
```

---

## API 接口

### 1. 激活许可证（POST /api/v1/licenses/activate）

**请求体**：
```json
{
  "licenseKey": "XXXX-XXXX-XXXX-XXXX",
  "hardwareFingerprint": "A1B2C3"  // 服务器硬件指纹
}
```

**响应**：
```json
{
  "success": true,
  "data": {
    "id": 123,
    "licenseKey": "XXXX-XXXX-XXXX-XXXX",
    "status": "Active",
    "activatedAt": "2026-03-12T10:00:00Z"
  }
}
```

### 2. 查询服务器硬件状态（GET /api/v1/server/hardware-status）

**响应**：
```json
{
  "success": true,
  "data": {
    "status": "Intact",
    "hardwareFingerprint": "A1B2C3",
    "cpuInfo": "Intel Core i7|Cores:8",
    "motherboardSerial": "ASUS|0B8A123456",
    "storageDeviceSerial": "Samsung SSD|SN1234567890",
    "nicMacAddress": "00:11:22:33:44:55",
    "osVersionInfo": "Windows 11|Build:22621",
    "systemUuid": "550e8400-e29b-41d4-a716-446655440000",
    "firmwareVersion": "AMI|1.2.3",
    "capturedAt": "2026-03-12T10:30:00Z",
    "riskLevel": "Safe",
    "isHealthy": true
  }
}
```

---

## 错误处理

### 激活时错误

```
400 Bad Request
- SERVER_HARDWARE_FINGERPRINT_REQUIRED: 缺少服务器硬件指纹
- SERVER_HARDWARE_FINGERPRINT_INVALID: 硬件指纹格式无效
- LICENSE_SERVER_MISMATCH: 许可证已绑定到不同的服务器

404 Not Found
- LICENSE_NOT_FOUND: 授权码不存在
```

### 后续请求错误

```
400 Bad Request
- SERVER_HARDWARE_MISMATCH: 当前服务器硬件与许可证不匹配
- SERVER_HARDWARE_COMPROMISED: 服务器硬件状态异常
- SERVER_HARDWARE_CRITICAL: 服务器硬件处于严重受损状态
- SERVER_HARDWARE_VERIFICATION_FAILED: 无法验证服务器硬件
```

---

## 日志示例

### 激活时

```
[INFO] 服务器硬件采集完成，指纹: A1B2C3
[DEBUG] 采集 CPU 信息: Intel Core i7|Cores:8
[DEBUG] 采集主板序列号: ASUS|0B8A123456
[DEBUG] 采集硬盘序列号: Samsung SSD|SN1234567890
[INFO] 硬件指纹验证通过: A1B2C3（仅格式检查）
[INFO] 许可证 123 激活成功，已绑定到服务器硬件 A1B2C3
```

### 验证时正常

```
[INFO] HardwareGuardBehavior running for GetLicenseQuery
[INFO] 服务器硬件采集完成，指纹: A1B2C3
[INFO] 服务器硬件指纹匹配成功（A1B2C3）
[INFO] 服务器硬件状态正常，指纹: A1B2C3
```

### 硬件异常

```
[ERROR] 服务器硬件指纹不匹配！许可证绑定的指纹: A1B2C3, 当前指纹: X9Y8Z7。
[ERROR] 许可证可能被转移到了不同的服务器。
[ERROR] 拒绝请求：SERVER_HARDWARE_MISMATCH

[WARN] 服务器硬件状态异常！操作系统版本或 Build 变化... 变化部件: OsVersion
[ERROR] 服务器硬件处于危险状态！系统被严重篡改或克隆，多个关键组件变化
```

---

## 还需要完成的工作

### 1. 数据库迁移 (~10 分钟)

需要创建迁移脚本：
```sql
-- 添加新列
ALTER TABLE Licenses ADD ServerHardwareFingerprint NVARCHAR(6) NULL;
ALTER TABLE Licenses ADD ServerHardwareVerifiedAt DATETIME2 NULL;

-- 可选：删除旧列（如果确认不需要）
-- ALTER TABLE Licenses DROP COLUMN HardwareFingerprint;
```

### 2. Service 注册 (~5 分钟)

在 `Insight.Web/Program.cs` 中：

```csharp
// 注册服务器硬件检测器
if (OperatingSystem.IsWindows())
{
    builder.Services.AddSingleton<IServerHardwareDetector, WindowsServerHardwareDetector>();
}
else if (OperatingSystem.IsLinux())
{
    builder.Services.AddSingleton<IServerHardwareDetector, LinuxServerHardwareDetector>();
}
else if (OperatingSystem.IsMacOS())
{
    builder.Services.AddSingleton<IServerHardwareDetector, MacOsServerHardwareDetector>();
}
```

### 3. API 路由 (~5 分钟)

在 `Insight.Web/Controllers/Api/ServerController.cs` 中：

```csharp
[ApiController]
[Route("api/v1/server")]
public class ServerController : ControllerBase
{
    private readonly IQueryBus _queryBus;

    [HttpGet("hardware-status")]
    public async Task<IActionResult> GetHardwareStatusAsync(CancellationToken cancellationToken)
    {
        var query = new GetServerHardwareStatusQuery();
        var result = await _queryBus.SendAsync<GetServerHardwareStatusQuery, ServerHardwareStatusDto>(
            query, cancellationToken);
        
        if (result == null)
            return NotFound();
        
        return Ok(result);
    }
}
```

### 4. Linux & macOS 实现 (~30 分钟)
- `LinuxServerHardwareDetector.cs`
- `MacOsServerHardwareDetector.cs`

---

## 测试建议

### 单元测试

```csharp
[Test]
public async Task CaptureHardwareState_Should_Return_Valid_Snapshot()
{
    var snapshot = await _detector.CaptureHardwareStateAsync();
    
    Assert.That(snapshot.Fingerprint, Is.Not.Null.And.Length.EqualTo(6));
    Assert.That(snapshot.MotherboardSerial, Is.Not.Empty);
    Assert.That(snapshot.SystemUuid, Is.Not.Empty);
}

[Test]
public void ComputeFingerprint_Should_Be_Deterministic()
{
    var snapshot = new ServerHardwareSnapshot { ... };
    var fp1 = _detector.ComputeServerFingerprint(snapshot);
    var fp2 = _detector.ComputeServerFingerprint(snapshot);
    
    Assert.That(fp1, Is.EqualTo(fp2));
}

[Test]
public void VerifyHardwareIntegrity_Should_Detect_CPU_Change()
{
    var baseline = new ServerHardwareSnapshot { CpuInfo = "Intel i7" };
    var current = new ServerHardwareSnapshot { CpuInfo = "AMD Ryzen" };
    
    var result = _detector.VerifyHardwareIntegrity(baseline);
    
    Assert.That(result.Status, Is.EqualTo(HardwareStatusEnum.Compromised));
    Assert.That(result.RiskLevel, Is.GreaterThanOrEqualTo(HardwareRiskLevel.High));
}
```

### 集成测试

```csharp
[Test]
public async Task Activate_Should_Bind_License_To_Server()
{
    var command = new ActivateLicenseCommand 
    { 
        LicenseKey = "TEST-KEY",
        HardwareFingerprint = "A1B2C3"
    };
    
    var result = await _handler.HandleAsync(command);
    
    Assert.That(result.IsSuccess, Is.True);
    var license = _dbContext.Licenses.First();
    Assert.That(license.ServerHardwareFingerprint, Is.EqualTo("A1B2C3"));
}

[Test]
public void HardwareGuardBehavior_Should_Reject_Mismatched_Fingerprint()
{
    // 许可证绑定到 A1B2C3，但当前硬件是 X9Y8Z7
    var request = new GetLicenseQuery() { ... };
    
    Assert.ThrowsAsync<ApplicationException>(
        () => _behavior.Handle(request, next, CancellationToken.None),
        "SERVER_HARDWARE_MISMATCH");
}
```

---

## 安全分析

### ✅ 能防护的场景

1. **许可证被转移到其他服务器** - 指纹不匹配，拒绝 ✅
2. **服务器硬件被更换** - 关键组件变化，高风险 ✅
3. **操作系统被降级** - Build Number 变化，中等风险 ✅
4. **系统被克隆** - UUID 改变，高风险 ✅
5. **系统被入侵且篡改** - 多个组件改变，极高风险 ✅

### ❌ 无法防护的场景

1. **完美克隆硬件信息** - 耗资巨大，不现实
2. **服务器被物理更换但硬件参数相同** - 无法区分
3. **BIOS 级别的硬件序列号篡改** - 需要 TPM（超出范围）

---

## 总结

**核心改变**：
- ❌ 从验证客户端硬件 → ✅ 验证服务器硬件
- ❌ 防止客户端转移 → ✅ 防止许可证被转移到其他服务器
- ❌ 采集客户端信息 → ✅ 采集服务器信息
- ❌ 无查询接口 → ✅ 提供硬件状态查询接口

**状态**：
- ✅ 核心接口和实现完成
- ✅ HardwareGuardBehavior 改进完成
- ✅ License 模型更新完成
- ✅ 激活处理器更新完成
- ⏳ 还需要：数据库迁移、Service 注册、API 路由、Linux/macOS 实现

