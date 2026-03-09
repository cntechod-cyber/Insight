namespace Insight.Tests.Behaviors;

/// <summary>
/// 脱敏测试请求模型，包含多个敏感字段。
/// </summary>
public class SensitiveTestRequest
{
    /// <summary>
    /// 管理员密钥字段。
    /// </summary>
    public string AdminKey { get; set; } = string.Empty;
    /// <summary>
    /// 授权密钥字段。
    /// </summary>
    public string LicenseKey { get; set; } = string.Empty;
    /// <summary>
    /// 硬件指纹字段。
    /// </summary>
    public string HardwareFingerprint { get; set; } = string.Empty;
    /// <summary>
    /// 嵌套载荷字段。
    /// </summary>
    public SensitiveNestedPayload Payload { get; set; } = new();
}
