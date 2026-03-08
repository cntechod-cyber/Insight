namespace Insight.Application.Validation;

public static class InputFormatValidator
{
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
