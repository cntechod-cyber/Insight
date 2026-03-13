namespace Insight.Application.Models;

/// <summary>
/// 许可证证书校验结果。
/// </summary>
/// <param name="IsValid">是否校验通过。</param>
/// <param name="ErrorCode">失败时的错误编码。</param>
/// <param name="ErrorMessage">失败时的错误信息。</param>
/// <param name="Claims">校验通过后解析出的证书声明。</param>
public sealed record LicenseCertificateValidationResult(bool IsValid, string? ErrorCode, string? ErrorMessage, LicenseCertificateClaims? Claims);
