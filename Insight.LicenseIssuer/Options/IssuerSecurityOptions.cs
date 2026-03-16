namespace Insight.LicenseIssuer.Options;

/// <summary>
/// 签发服务安全配置。
/// </summary>
public sealed class IssuerSecurityOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "IssuerSecurity";

    /// <summary>
    /// 在线签发接口密钥。
    /// </summary>
    public string IssueApiKey { get; set; } = string.Empty;

    /// <summary>
    /// 外部授权心跳接口密钥。
    /// </summary>
    public string HeartbeatApiKey { get; set; } = string.Empty;

    /// <summary>
    /// RSA 私钥文件路径。
    /// </summary>
    public string PrivateKeyPemFilePath { get; set; } = string.Empty;

    /// <summary>
    /// 业务系统许可证解密公钥文件路径。
    /// </summary>
    public string ConsumerEncryptionPublicKeyPemFilePath { get; set; } = string.Empty;

    /// <summary>
    /// 业务系统许可证解密公钥内容。
    /// </summary>
    public string ConsumerEncryptionPublicKeyPem { get; set; } = string.Empty;

    /// <summary>
    /// 许可证加密密钥标识。
    /// </summary>
    public string EncryptionKeyId { get; set; } = "issuer-default";
}