using Insight.Application.Models;

namespace Insight.Application.Interfaces;

/// <summary>
/// 许可证证书验签服务接口。
/// </summary>
public interface ILicenseCertificateVerifier
{
    /// <summary>
    /// 校验证书载荷与签名并解析证书声明。
    /// </summary>
    /// <param name="certificatePayload">证书载荷字符串。</param>
    /// <param name="certificateSignature">证书签名字符串。</param>
    /// <returns>证书校验结果。</returns>
    LicenseCertificateValidationResult Verify(string certificatePayload, string certificateSignature);
}
