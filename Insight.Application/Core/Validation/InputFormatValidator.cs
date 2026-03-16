namespace Insight.Application.Core.Validation;

/// <summary>
/// 输入格式校验工具，提供常用输入字段格式验证能力。
/// </summary>
public static class InputFormatValidator
{
    /// <summary>
    /// 校验硬件指纹格式是否有效。
    /// 支持两种格式：
    /// 1. 系统生成的十六进制格式（恰好 16 字符，如 "A1B2C3D4E5F60718"）
    /// 2. 用户自定义格式（8-128 字符，支持字母、数字、'-'、'_'、':'，但不能全为十六进制字符）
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
        
        // 检查是否为系统生成的十六进制格式（恰好 16 字符，全为十六进制字符）
        bool isHexFormat = candidate.Length == 16 && candidate.All(ch => char.IsAsciiHexDigit(ch));
        
        // 检查是否为用户自定义格式（8-128 字符，不能全部是十六进制字符）
        bool isCustomFormat = candidate.Length >= 8 && candidate.Length <= 128
            && candidate.All(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == ':')
            && !candidate.All(ch => char.IsAsciiHexDigit(ch));
        
        return isHexFormat || isCustomFormat;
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


