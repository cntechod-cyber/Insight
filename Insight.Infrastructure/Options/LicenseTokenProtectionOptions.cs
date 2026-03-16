namespace Insight.Infrastructure.Options;

/// <summary>
/// 许可证令牌解密配置。
/// </summary>
public sealed class LicenseTokenProtectionOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "LicenseTokenProtection";

    /// <summary>
    /// 是否允许兼容旧的明文 Base64 令牌。
    /// </summary>
    public bool AllowLegacyPlainTextToken { get; set; } = true;

    /// <summary>
    /// 令牌解密私钥文件路径。
    /// </summary>
    public string PrivateKeyPemFilePath { get; set; } = string.Empty;

    /// <summary>
    /// 令牌解密私钥内容。
    /// </summary>
    public string PrivateKeyPem { get; set; } = string.Empty;
}