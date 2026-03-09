namespace Insight.Tests.Behaviors;

/// <summary>
/// 脱敏测试嵌套载荷模型。
/// </summary>
public class SensitiveNestedPayload
{
    /// <summary>
    /// 恢复令牌字段。
    /// </summary>
    public string RecoveryToken { get; set; } = string.Empty;
}
