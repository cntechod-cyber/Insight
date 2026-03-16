using Insight.Infrastructure.Core.Data;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Web.Core.Observability;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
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
    /// 数据库上下文，用于读取用户与会话数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化请求头认证处理器实例。
    /// </summary>
    /// <param name="options">认证配置监视器</param>
    /// <param name="logger">日志工厂</param>
    /// <param name="encoder">URL 编码器</param>
    /// <param name="dbContext">数据库上下文</param>
    public HeaderAuthenticationHandler(IOptionsMonitor<HeaderAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder, AppDbContext dbContext, ITimeProvider? timeProvider = null)
        : base(options, logger, encoder)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行当前请求的认证流程并返回认证结果。
    /// </summary>
    /// <returns>认证结果</returns>
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.TryGetValue(Options.SessionTokenHeaderName, out var incomingSessionToken)
            && !string.IsNullOrWhiteSpace(incomingSessionToken.ToString()))
        {
            return await AuthenticateBySessionAsync(incomingSessionToken.ToString());
        }

        if (string.IsNullOrWhiteSpace(Options.ApiKey))
        {
            return AuthenticateResult.NoResult();
        }

        if (!Request.Headers.TryGetValue(Options.ApiKeyHeaderName, out var incomingApiKey)
            || string.IsNullOrWhiteSpace(incomingApiKey.ToString()))
        {
            return AuthenticateResult.NoResult();
        }

        string incomingApiKeyValue = incomingApiKey.ToString();
        if (!IsApiKeyMatch(incomingApiKeyValue, Options.ApiKey))
        {
            return AuthenticateResult.NoResult();
        }

        if (!Request.Headers.TryGetValue(Options.UserIdHeaderName, out var incomingUserId)
            || string.IsNullOrWhiteSpace(incomingUserId.ToString()))
        {
            return AuthenticateResult.Fail("user id header is missing");
        }

        List<Claim> claims = new()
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
        return AuthenticateResult.Success(ticket);
    }

    private static bool IsApiKeyMatch(string incomingApiKey, string expectedApiKey)
    {
        byte[] incomingBytes = Encoding.UTF8.GetBytes(incomingApiKey);
        byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedApiKey);
        return CryptographicOperations.FixedTimeEquals(incomingBytes, expectedBytes);
    }

    private async Task<AuthenticateResult> AuthenticateBySessionAsync(string rawToken)
    {
        string tokenHash = HashHelper.Sha256(rawToken);
        DateTime now = _timeProvider.UtcNow;
        var session = await _dbContext.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash && item.RevokedAtUtc == null && item.ExpiresAtUtc > now);
        if (session == null)
        {
            return AuthenticateResult.Fail("session token is invalid");
        }

        var user = await _dbContext.UserAccounts.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == session.UserId && !item.IsDeleted);
        if (user == null || user.Status != UserStatus.Active)
        {
            return AuthenticateResult.Fail("user is invalid");
        }

        List<Claim> claims = new()
        {
            new("sub", user.UserId),
            new("user_id", user.UserId),
            new(ClaimTypes.NameIdentifier, user.UserId),
            new("permission_version", session.SessionVersion)
        };

        foreach (string role in DeserializeRoles(user.Roles))
        {
            claims.Add(new Claim("role", role));
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, HeaderAuthenticationOptions.SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, HeaderAuthenticationOptions.SchemeName);
        return AuthenticateResult.Success(ticket);
    }

    private static IReadOnlyCollection<string> DeserializeRoles(string serializedRoles)
    {
        if (string.IsNullOrWhiteSpace(serializedRoles))
        {
            return Array.Empty<string>();
        }

        return serializedRoles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}


