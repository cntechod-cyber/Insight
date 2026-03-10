using Insight.Web.Services.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace Insight.Web.Services.Authentication;

/// <summary>
/// 基于请求头的认证处理器。
/// </summary>
public sealed class HeaderAuthenticationHandler : AuthenticationHandler<HeaderAuthenticationOptions>
{
    /// <summary>
    /// 初始化请求头认证处理器实例。
    /// </summary>
    /// <param name="options">认证配置监视器</param>
    /// <param name="logger">日志工厂</param>
    /// <param name="encoder">URL 编码器</param>
    public HeaderAuthenticationHandler(
        IOptionsMonitor<HeaderAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    /// <summary>
    /// 执行当前请求的认证流程并返回认证结果。
    /// </summary>
    /// <returns>认证结果</returns>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (string.IsNullOrWhiteSpace(Options.ApiKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("authentication api key is not configured"));
        }

        if (!Request.Headers.TryGetValue(Options.ApiKeyHeaderName, out var incomingApiKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string incomingApiKeyValue = incomingApiKey.ToString();
        if (!IsApiKeyMatch(incomingApiKeyValue, Options.ApiKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!Request.Headers.TryGetValue(Options.UserIdHeaderName, out var incomingUserId)
            || string.IsNullOrWhiteSpace(incomingUserId.ToString()))
        {
            return Task.FromResult(AuthenticateResult.Fail("user id header is missing"));
        }

        var claims = new List<Claim>
        {
            new("sub", incomingUserId.ToString()),
            new("user_id", incomingUserId.ToString()),
            new(ClaimTypes.NameIdentifier, incomingUserId.ToString())
        };

        if (Request.Headers.TryGetValue(Options.UserRolesHeaderName, out var incomingRoles))
        {
            string[] roles = incomingRoles.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (string role in roles
                         .Where(x => !string.IsNullOrWhiteSpace(x))
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                claims.Add(new Claim("role", role));
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        if (Request.Headers.TryGetValue(Options.PermissionVersionHeaderName, out var permissionVersion)
            && !string.IsNullOrWhiteSpace(permissionVersion.ToString()))
        {
            claims.Add(new Claim("permission_version", permissionVersion.ToString()));
        }

        var identity = new ClaimsIdentity(claims, HeaderAuthenticationOptions.SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, HeaderAuthenticationOptions.SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private static bool IsApiKeyMatch(string incomingApiKey, string expectedApiKey)
    {
        byte[] incomingBytes = Encoding.UTF8.GetBytes(incomingApiKey);
        byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedApiKey);
        return CryptographicOperations.FixedTimeEquals(incomingBytes, expectedBytes);
    }
}
