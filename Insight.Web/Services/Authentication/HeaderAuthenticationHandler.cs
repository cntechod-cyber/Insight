using Insight.Application.Modules.PermissionManagement.Interfaces;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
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
/// 基于受信请求头的认证处理器。
/// </summary>
public sealed class HeaderAuthenticationHandler : AuthenticationHandler<HeaderAuthenticationOptions>
{
    /// <summary>
    /// 数据库上下文，用于加载用户和会话信息。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 用户权限会话版本存储，用于写入服务端权限版本声明。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore? _sessionVersionStore;

    /// <summary>
    /// 时间提供器，用于校验会话过期时间。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化请求头认证处理器实例。
    /// </summary>
    /// <param name="options">认证配置监视器。</param>
    /// <param name="logger">日志工厂。</param>
    /// <param name="encoder">URL 编码器。</param>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public HeaderAuthenticationHandler(IOptionsMonitor<HeaderAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder, AppDbContext dbContext, IUserPermissionSessionVersionStore? sessionVersionStore = null, ITimeProvider? timeProvider = null)
        : base(options, logger, encoder)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionVersionStore = sessionVersionStore;
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 执行当前请求的认证流程。
    /// </summary>
    /// <returns>认证结果。</returns>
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

        string userId = incomingUserId.ToString().Trim();
        UserAccount? user = await _dbContext.UserAccounts.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted);
        if (user == null || user.Status != UserStatus.Active)
        {
            return AuthenticateResult.Fail("user is invalid");
        }

        List<Claim> claims = new()
        {
            new("sub", user.UserId),
            new("user_id", user.UserId),
            new(ClaimTypes.NameIdentifier, user.UserId)
        };

        foreach (string role in DeserializeRoles(user.Roles))
        {
            claims.Add(new Claim("role", role));
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        string permissionVersion = _sessionVersionStore == null
            ? string.Empty
            : await _sessionVersionStore.GetOrCreateAsync(user.UserId, Context.RequestAborted);
        if (!string.IsNullOrWhiteSpace(permissionVersion))
        {
            claims.Add(new Claim("permission_version", permissionVersion));
        }

        ClaimsIdentity identity = new(claims, HeaderAuthenticationOptions.SchemeName);
        ClaimsPrincipal principal = new(identity);
        AuthenticationTicket ticket = new(principal, HeaderAuthenticationOptions.SchemeName);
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
        UserSession? session = await _dbContext.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash && item.RevokedAtUtc == null && item.ExpiresAtUtc > now);
        if (session == null)
        {
            return AuthenticateResult.Fail("session token is invalid");
        }

        UserAccount? user = await _dbContext.UserAccounts.AsNoTracking()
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

        ClaimsIdentity identity = new(claims, HeaderAuthenticationOptions.SchemeName);
        ClaimsPrincipal principal = new(identity);
        AuthenticationTicket ticket = new(principal, HeaderAuthenticationOptions.SchemeName);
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
