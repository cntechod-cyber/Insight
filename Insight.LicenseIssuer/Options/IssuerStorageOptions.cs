namespace Insight.LicenseIssuer.Options;

/// <summary>
/// 签发服务存储配置。
/// </summary>
public sealed class IssuerStorageOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "IssuerStorage";

    /// <summary>
    /// 已签发许可证注册表文件路径。
    /// </summary>
    public string RegistryFilePath { get; set; } = "issuer-issued-licenses.json";
}