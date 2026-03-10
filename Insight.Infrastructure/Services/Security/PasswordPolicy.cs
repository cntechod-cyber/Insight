using Insight.Application.Modules.Auth.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 类型定义。
/// </summary>
public static class PasswordPolicy
{
    /// <summary>
    /// 方法定义。
    /// </summary>
    public static bool IsValid(string password, AuthSecurityOptions options)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        if (password.Length < options.MinimumPasswordLength)
        {
            return false;
        }

        if (options.RequireLetter && !password.Any(char.IsLetter))
        {
            return false;
        }

        if (options.RequireDigit && !password.Any(char.IsDigit))
        {
            return false;
        }

        return true;
    }
}
