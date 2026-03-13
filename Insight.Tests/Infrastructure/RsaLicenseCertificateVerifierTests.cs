using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Security;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// RSA 许可证证书验签测试。
/// </summary>
[TestFixture]
public class RsaLicenseCertificateVerifierTests
{
    [Test]
    public void Should_VerifySuccessfully_When_PublicKeyLoadedFromFile()
    {
        using RSA rsa = RSA.Create(2048);
        string publicKeyPem = rsa.ExportRSAPublicKeyPem();
        string payload = JsonSerializer.Serialize(new
        {
            licenseKey = "LIC-FILE-001",
            expiresAtUtc = DateTime.UtcNow.AddDays(7)
        });
        byte[] signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        string signature = Convert.ToBase64String(signatureBytes);
        string filePath = Path.Combine(Path.GetTempPath(), $"insight-license-pub-{Guid.NewGuid():N}.pem");

        try
        {
            File.WriteAllText(filePath, publicKeyPem, Encoding.UTF8);
            var options = Options.Create(new LicenseCertificateOptions
            {
                Enabled = true,
                RequireSignedCertificate = true,
                PublicKeyPemFilePath = filePath
            });
            var verifier = new RsaLicenseCertificateVerifier(options);

            var result = verifier.Verify(payload, signature);

            result.IsValid.Should().BeTrue();
            result.Claims.Should().NotBeNull();
            result.Claims!.LicenseKey.Should().Be("LIC-FILE-001");
        }
        finally
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    [Test]
    public void Should_ReturnFailure_When_PublicKeyFileMissing()
    {
        var options = Options.Create(new LicenseCertificateOptions
        {
            Enabled = true,
            RequireSignedCertificate = true,
            PublicKeyPemFilePath = Path.Combine(Path.GetTempPath(), $"insight-license-pub-missing-{Guid.NewGuid():N}.pem")
        });
        var verifier = new RsaLicenseCertificateVerifier(options);

        var result = verifier.Verify("{}", "U0lHTg==");

        result.IsValid.Should().BeFalse();
        result.ErrorCode.Should().Be("LICENSE_CERTIFICATE_PUBLIC_KEY_FILE_NOT_FOUND");
    }
}