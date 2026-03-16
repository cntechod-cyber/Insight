using Insight.Application.Modules.Auth.Options;

namespace Insight.Infrastructure.Modules.Auth.Services;

/// <summary>
/// 密码校验策略。
/// </summary>
public static class PasswordPolicy
{
    /// <summary>
    /// 校验密码是否满足安全策略。
    /// </summary>
    /// <param name="password">待校验密码。</param>
    /// <param name="options">密码安全配置。</param>
    /// <returns>满足要求返回 true，否则返回 false。</returns>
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


