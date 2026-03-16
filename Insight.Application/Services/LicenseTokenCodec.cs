using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Insight.Application.Models;

namespace Insight.Application.Services;

/// <summary>
/// 许可证令牌编解码器。
/// </summary>
public static class LicenseTokenCodec
{
    private const string EncryptedTokenVersion = "v2";
    private const string EncryptedTokenAlgorithm = "RSA-OAEP-256+A256GCM";

    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 将签名包编码为许可证令牌。
    /// </summary>
    /// <param name="envelope">签名包。</param>
    /// <returns>许可证令牌。</returns>
    public static string Encode(SignedLicenseEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        string json = JsonSerializer.Serialize(envelope);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    /// <summary>
    /// 将签名包编码为加密许可证令牌。
    /// </summary>
    /// <param name="envelope">签名包。</param>
    /// <param name="encryptionPublicKeyPem">用于加密内容密钥的 RSA 公钥。</param>
    /// <param name="keyId">密钥标识。</param>
    /// <returns>加密许可证令牌。</returns>
    public static string EncodeEncrypted(SignedLicenseEnvelope envelope, string encryptionPublicKeyPem, string? keyId = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (string.IsNullOrWhiteSpace(encryptionPublicKeyPem))
        {
            throw new InvalidOperationException("许可证加密公钥未配置。");
        }

        byte[] plainBytes = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonSerializerOptions);
        byte[] contentKey = RandomNumberGenerator.GetBytes(32);
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        byte[] cipherText = new byte[plainBytes.Length];
        byte[] tag = new byte[16];

        using (AesGcm aesGcm = new(contentKey, tag.Length))
        {
            aesGcm.Encrypt(nonce, plainBytes, cipherText, tag);
        }

        byte[] encryptedKey;
        using (RSA rsa = RSA.Create())
        {
            rsa.ImportFromPem(encryptionPublicKeyPem);
            encryptedKey = rsa.Encrypt(contentKey, RSAEncryptionPadding.OaepSHA256);
        }

        EncryptedLicenseTokenEnvelope tokenEnvelope = new()
        {
            Version = EncryptedTokenVersion,
            Algorithm = EncryptedTokenAlgorithm,
            KeyId = string.IsNullOrWhiteSpace(keyId) ? null : keyId.Trim(),
            EncryptedKey = ToBase64Url(encryptedKey),
            Nonce = ToBase64Url(nonce),
            Tag = ToBase64Url(tag),
            CipherText = ToBase64Url(cipherText)
        };

        return ToBase64Url(JsonSerializer.SerializeToUtf8Bytes(tokenEnvelope, JsonSerializerOptions));
    }

    /// <summary>
    /// 尝试从许可证令牌解码签名包。
    /// </summary>
    /// <param name="licenseToken">许可证令牌。</param>
    /// <param name="envelope">解码得到的签名包。</param>
    /// <returns>是否解码成功。</returns>
    public static bool TryDecode(string licenseToken, string? decryptionPrivateKeyPem, bool allowLegacyPlainTextToken, out SignedLicenseEnvelope? envelope)
    {
        envelope = null;
        if (string.IsNullOrWhiteSpace(licenseToken))
        {
            return false;
        }

        try
        {
            byte[] bytes = FromBase64UrlOrBase64(licenseToken.Trim());
            string json = Encoding.UTF8.GetString(bytes);

            EncryptedLicenseTokenEnvelope? encryptedEnvelope = null;
            try
            {
                encryptedEnvelope = JsonSerializer.Deserialize<EncryptedLicenseTokenEnvelope>(json, JsonSerializerOptions);
            }
            catch (JsonException)
            {
            }

            if (encryptedEnvelope != null
                && string.Equals(encryptedEnvelope.Version, EncryptedTokenVersion, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(encryptedEnvelope.EncryptedKey)
                && !string.IsNullOrWhiteSpace(encryptedEnvelope.Nonce)
                && !string.IsNullOrWhiteSpace(encryptedEnvelope.Tag)
                && !string.IsNullOrWhiteSpace(encryptedEnvelope.CipherText))
            {
                if (string.IsNullOrWhiteSpace(decryptionPrivateKeyPem))
                {
                    return false;
                }

                byte[] decryptedKey;
                using (RSA rsa = RSA.Create())
                {
                    rsa.ImportFromPem(decryptionPrivateKeyPem);
                    decryptedKey = rsa.Decrypt(FromBase64UrlOrBase64(encryptedEnvelope.EncryptedKey), RSAEncryptionPadding.OaepSHA256);
                }

                byte[] nonce = FromBase64UrlOrBase64(encryptedEnvelope.Nonce);
                byte[] tag = FromBase64UrlOrBase64(encryptedEnvelope.Tag);
                byte[] cipherText = FromBase64UrlOrBase64(encryptedEnvelope.CipherText);
                byte[] plainBytes = new byte[cipherText.Length];
                using (AesGcm aesGcm = new(decryptedKey, tag.Length))
                {
                    aesGcm.Decrypt(nonce, cipherText, tag, plainBytes);
                }

                envelope = JsonSerializer.Deserialize<SignedLicenseEnvelope>(plainBytes, JsonSerializerOptions);
                return envelope != null
                    && !string.IsNullOrWhiteSpace(envelope.CertificatePayload)
                    && !string.IsNullOrWhiteSpace(envelope.CertificateSignature);
            }

            if (!allowLegacyPlainTextToken)
            {
                return false;
            }

            envelope = JsonSerializer.Deserialize<SignedLicenseEnvelope>(json, JsonSerializerOptions);
            return envelope != null
                && !string.IsNullOrWhiteSpace(envelope.CertificatePayload)
                && !string.IsNullOrWhiteSpace(envelope.CertificateSignature);
        }
        catch
        {
            envelope = null;
            return false;
        }
    }

    private static string ToBase64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] FromBase64UrlOrBase64(string value)
    {
        string normalized = value.Replace('-', '+').Replace('_', '/');
        int padding = normalized.Length % 4;
        if (padding > 0)
        {
            normalized = normalized.PadRight(normalized.Length + (4 - padding), '=');
        }

        return Convert.FromBase64String(normalized);
    }
}