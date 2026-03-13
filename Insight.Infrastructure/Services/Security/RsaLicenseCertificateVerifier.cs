using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 基于 RSA 的许可证证书验签实现。
/// </summary>
public sealed class RsaLicenseCertificateVerifier : ILicenseCertificateVerifier
{
    /// <summary>
    /// JSON 反序列化配置。
    /// </summary>
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 许可证证书配置项。
    /// </summary>
    private readonly LicenseCertificateOptions _options;

    /// <summary>
    /// 初始化 RSA 许可证证书验签实现。
    /// </summary>
    /// <param name="options">许可证证书配置项。</param>
    public RsaLicenseCertificateVerifier(IOptions<LicenseCertificateOptions> options)
    {
        _options = options?.Value ?? new LicenseCertificateOptions();
    }

    /// <summary>
    /// 校验证书载荷与签名并解析声明信息。
    /// </summary>
    /// <param name="certificatePayload">证书载荷字符串。</param>
    /// <param name="certificateSignature">证书签名字符串。</param>
    /// <returns>证书校验结果。</returns>
    public LicenseCertificateValidationResult Verify(string certificatePayload, string certificateSignature)
    {
        if (!_options.Enabled)
        {
            return new LicenseCertificateValidationResult(true, null, null, null);
        }

        if (string.IsNullOrWhiteSpace(certificatePayload) || string.IsNullOrWhiteSpace(certificateSignature))
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_REQUIRED", "授权证书和签名不能为空。", null);
        }

        LicenseCertificateValidationResult? publicKeyValidationResult = TryResolvePublicKeyPem(out string? publicKeyPem);
        if (publicKeyValidationResult != null)
        {
            return publicKeyValidationResult;
        }

        byte[] payloadBytes = Encoding.UTF8.GetBytes(certificatePayload);
        byte[] signatureBytes;
        try
        {
            signatureBytes = Convert.FromBase64String(certificateSignature);
        }
        catch (FormatException)
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_SIGNATURE_INVALID", "授权签名格式无效。", null);
        }

        bool verified;
        try
        {
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);
            verified = rsa.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (Exception)
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_VERIFY_ERROR", "授权证书验签失败。", null);
        }

        if (!verified)
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_SIGNATURE_INVALID", "授权签名无效。", null);
        }

        SignedLicenseCertificatePayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<SignedLicenseCertificatePayload>(certificatePayload, JsonSerializerOptions);
        }
        catch (JsonException)
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_PAYLOAD_INVALID", "授权证书载荷格式无效。", null);
        }

        if (payload == null || string.IsNullOrWhiteSpace(payload.LicenseKey))
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_PAYLOAD_INVALID", "授权证书缺少 LicenseKey。", null);
        }

        if (payload.ExpiresAtUtc == default)
        {
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_PAYLOAD_INVALID", "授权证书缺少 ExpiresAtUtc。", null);
        }

        LicenseCertificateClaims claims = new(
            payload.LicenseKey.Trim(),
            payload.ExpiresAtUtc,
            payload.Modules,
            payload.Features,
            payload.MaxNodes,
            payload.MaxDailyRequests,
            payload.MaxConcurrentSessions);
        return new LicenseCertificateValidationResult(true, null, null, claims);
    }

    /// <summary>
    /// 解析可用的 RSA 公钥 PEM 内容。
    /// </summary>
    /// <param name="publicKeyPem">解析得到的公钥内容。</param>
    /// <returns>失败时返回校验结果，成功时返回 null。</returns>
    private LicenseCertificateValidationResult? TryResolvePublicKeyPem(out string publicKeyPem)
    {
        if (!string.IsNullOrWhiteSpace(_options.PublicKeyPemFilePath))
        {
            if (!File.Exists(_options.PublicKeyPemFilePath))
            {
                publicKeyPem = string.Empty;
                return new LicenseCertificateValidationResult(
                    false,
                    "LICENSE_CERTIFICATE_PUBLIC_KEY_FILE_NOT_FOUND",
                    "授权证书公钥文件不存在。",
                    null);
            }

            try
            {
                publicKeyPem = File.ReadAllText(_options.PublicKeyPemFilePath, Encoding.UTF8);
            }
            catch (Exception)
            {
                publicKeyPem = string.Empty;
                return new LicenseCertificateValidationResult(
                    false,
                    "LICENSE_CERTIFICATE_PUBLIC_KEY_LOAD_FAILED",
                    "授权证书公钥文件加载失败。",
                    null);
            }

            if (string.IsNullOrWhiteSpace(publicKeyPem))
            {
                return new LicenseCertificateValidationResult(
                    false,
                    "LICENSE_CERTIFICATE_PUBLIC_KEY_MISSING",
                    "授权证书公钥未配置。",
                    null);
            }

            return null;
        }

        if (string.IsNullOrWhiteSpace(_options.PublicKeyPem))
        {
            publicKeyPem = string.Empty;
            return new LicenseCertificateValidationResult(false, "LICENSE_CERTIFICATE_PUBLIC_KEY_MISSING", "授权证书公钥未配置。", null);
        }

        publicKeyPem = _options.PublicKeyPem;
        return null;
    }
}
