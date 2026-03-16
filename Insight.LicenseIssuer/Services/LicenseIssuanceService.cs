using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Insight.Application.Models;
using Insight.Application.Services;
using Insight.LicenseIssuer.Models;
using Insight.LicenseIssuer.Options;
using Microsoft.Extensions.Options;

namespace Insight.LicenseIssuer.Services;

/// <summary>
/// 在线许可证签发服务。
/// </summary>
public sealed class LicenseIssuanceService
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly IssuedLicenseRegistry _registry;
    private readonly IssuerSecurityOptions _securityOptions;

    /// <summary>
    /// 初始化签发服务。
    /// </summary>
    /// <param name="registry">签发记录注册表。</param>
    /// <param name="securityOptions">安全配置。</param>
    public LicenseIssuanceService(IssuedLicenseRegistry registry, IOptions<IssuerSecurityOptions> securityOptions)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _securityOptions = securityOptions?.Value ?? throw new ArgumentNullException(nameof(securityOptions));
    }

    /// <summary>
    /// 签发许可证。
    /// </summary>
    /// <param name="request">签发请求。</param>
    /// <returns>签发结果。</returns>
    public IssueLicenseResponse Issue(IssueLicenseRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        string privateKeyPem = File.ReadAllText(_securityOptions.PrivateKeyPemFilePath, Encoding.UTF8);
        using RSA rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);

        var payloadObject = new
        {
            licenseKey = request.LicenseKey.Trim(),
            expiresAtUtc = request.ExpiresAtUtc,
            modules = request.Modules,
            features = request.Features,
            maxNodes = request.MaxNodes,
            maxDailyRequests = request.MaxDailyRequests,
            maxConcurrentSessions = request.MaxConcurrentSessions
        };
        string certificatePayload = JsonSerializer.Serialize(payloadObject, JsonSerializerOptions);
        byte[] signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(certificatePayload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        string certificateSignature = Convert.ToBase64String(signatureBytes);
        string licenseToken = LicenseTokenCodec.EncodeEncrypted(new SignedLicenseEnvelope
        {
            CertificatePayload = certificatePayload,
            CertificateSignature = certificateSignature
        }, ResolveConsumerEncryptionPublicKeyPem(), _securityOptions.EncryptionKeyId);

        _registry.Save(new IssuedLicenseRecord
        {
            LicenseKey = request.LicenseKey.Trim(),
            ExpiresAtUtc = request.ExpiresAtUtc,
            Modules = request.Modules,
            Features = request.Features,
            MaxNodes = request.MaxNodes,
            MaxDailyRequests = request.MaxDailyRequests,
            MaxConcurrentSessions = request.MaxConcurrentSessions,
            BoundHardwareFingerprint = request.PreferredHardwareFingerprint?.Trim() ?? string.Empty,
            IssuedAtUtc = DateTime.UtcNow,
            Status = "Active"
        });

        return new IssueLicenseResponse
        {
            LicenseKey = request.LicenseKey.Trim(),
            CertificatePayload = certificatePayload,
            CertificateSignature = certificateSignature,
            LicenseToken = licenseToken,
            IssuedAtUtc = DateTime.UtcNow
        };
    }

    private string ResolveConsumerEncryptionPublicKeyPem()
    {
        if (!string.IsNullOrWhiteSpace(_securityOptions.ConsumerEncryptionPublicKeyPemFilePath))
        {
            return File.ReadAllText(_securityOptions.ConsumerEncryptionPublicKeyPemFilePath, Encoding.UTF8);
        }

        if (!string.IsNullOrWhiteSpace(_securityOptions.ConsumerEncryptionPublicKeyPem))
        {
            return _securityOptions.ConsumerEncryptionPublicKeyPem;
        }

        throw new InvalidOperationException("未配置业务系统许可证解密公钥。");
    }
}