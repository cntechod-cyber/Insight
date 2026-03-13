namespace Insight.Application.Models;

/// <summary>
/// 许可证治理快照。
/// </summary>
public sealed class LicenseGovernanceSnapshot
{
    /// <summary>
    /// 是否启用许可证证书校验。
    /// </summary>
    public bool CertificateValidationEnabled { get; set; }

    /// <summary>
    /// 是否强制要求签名证书。
    /// </summary>
    public bool RequireSignedCertificate { get; set; }

    /// <summary>
    /// 公钥是否已配置。
    /// </summary>
    public bool PublicKeyConfigured { get; set; }

    /// <summary>
    /// 公钥来源。
    /// </summary>
    public string PublicKeySource { get; set; } = string.Empty;

    /// <summary>
    /// 当前签发模式。
    /// </summary>
    public string IssuanceMode { get; set; } = "OfflineSigner";

    /// <summary>
    /// 当前导入模式。
    /// </summary>
    public string ImportMode { get; set; } = "SignedLicenseJson";

    /// <summary>
    /// 授权码含义说明。
    /// </summary>
    public string LicenseKeyMeaning { get; set; } = "授权码就是 licenseKey，是许可证编号，不等于完整许可证文件。";

    /// <summary>
    /// 受许可证治理的维度。
    /// </summary>
    public string[] GovernedDimensions { get; set; } = [];

    /// <summary>
    /// 不受许可证限制的权限前缀。
    /// </summary>
    public string[] ExemptPermissionPrefixes { get; set; } = [];

    /// <summary>
    /// 不受许可证限制的权限集合。
    /// </summary>
    public string[] ExemptPermissions { get; set; } = [];

    /// <summary>
    /// 推荐导入流程。
    /// </summary>
    public string[] ActivationSteps { get; set; } = [];
}