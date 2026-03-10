using Insight.Application.Modules.Auth.Options;

namespace Insight.Infrastructure.Services.Security;

public static class PasswordPolicy
{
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
