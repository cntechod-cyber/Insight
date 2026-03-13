namespace Insight.Infrastructure.Options;

/// <summary>
/// 许可证证书配置项。
/// </summary>
public sealed class LicenseCertificateOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "LicenseCertificate";

    /// <summary>
    /// 是否启用证书校验。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 是否要求激活时必须提交签名证书。
    /// </summary>
    public bool RequireSignedCertificate { get; set; }

    /// <summary>
    /// 内置 RSA 公钥（PEM）。
    /// </summary>
    public string PublicKeyPem { get; set; } = string.Empty;

    /// <summary>
    /// RSA 公钥 PEM 文件路径。
    /// 优先级高于内联 PublicKeyPem，适合生产环境安全部署。
    /// </summary>
    public string PublicKeyPemFilePath { get; set; } = string.Empty;
}
