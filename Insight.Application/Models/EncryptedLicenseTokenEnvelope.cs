namespace Insight.Application.Models;

/// <summary>
/// 加密后的许可证令牌封装对象。
/// </summary>
public sealed class EncryptedLicenseTokenEnvelope
{
    /// <summary>
    /// 令牌版本。
    /// </summary>
    public string Version { get; set; } = "v2";

    /// <summary>
    /// 使用的算法标识。
    /// </summary>
    public string Algorithm { get; set; } = "RSA-OAEP-256+A256GCM";

    /// <summary>
    /// 密钥标识。
    /// </summary>
    public string? KeyId { get; set; }

    /// <summary>
    /// 经 RSA 加密的内容密钥。
    /// </summary>
    public string EncryptedKey { get; set; } = string.Empty;

    /// <summary>
    /// AES-GCM 随机数。
    /// </summary>
    public string Nonce { get; set; } = string.Empty;

    /// <summary>
    /// AES-GCM 认证标签。
    /// </summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>
    /// 加密后的密文内容。
    /// </summary>
    public string CipherText { get; set; } = string.Empty;
}