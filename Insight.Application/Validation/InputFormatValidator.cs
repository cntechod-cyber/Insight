namespace Insight.Application.Validation;

/// <summary>
/// 输入格式校验工具，提供常用输入字段格式验证能力。
/// </summary>
public static class InputFormatValidator
{
    /// <summary>
    /// 校验硬件指纹格式是否有效。
    /// </summary>
    /// <param name="fingerprint">硬件指纹。</param>
    /// <returns>格式有效返回 true，否则返回 false。</returns>
    public static bool IsValidHardwareFingerprint(string? fingerprint)
    {
        if (string.IsNullOrWhiteSpace(fingerprint))
        {
            return false;
        }

        string candidate = fingerprint.Trim();
        if (candidate.Length < 8 || candidate.Length > 128)
        {
            return false;
        }

        return candidate.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == ':');
    }

    /// <summary>
    /// 校验恢复令牌格式是否有效。
    /// </summary>
    /// <param name="token">恢复令牌。</param>
    /// <returns>格式有效返回 true，否则返回 false。</returns>
    public static bool IsValidRecoveryToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string candidate = token.Trim();
        if (candidate.Length < 12 || candidate.Length > 128)
        {
            return false;
        }

        return candidate.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_');
    }
}
