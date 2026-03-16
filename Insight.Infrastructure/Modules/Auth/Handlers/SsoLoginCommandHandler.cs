using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Models;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 单点登录命令处理器。
/// </summary>
public sealed class SsoLoginCommandHandler : ICommandHandler<SsoLoginCommand, LoginResult>
{
    /// <summary>
    /// 数据库上下文，用于读取用户数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 权限会话版本存储。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;
    /// <summary>
    /// 认证安全配置。
    /// </summary>
    private readonly AuthSecurityOptions _securityOptions;
    /// <summary>
    /// 单点登录配置。
    /// </summary>
    private readonly SsoOptions _ssoOptions;
    /// <summary>
    /// 会话仓储。
    /// </summary>
    private readonly IRepository<UserSession, int> _sessionRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化单点登录命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    /// <param name="securityOptions">认证安全配置。</param>
    /// <param name="ssoOptions">单点登录配置。</param>
    public SsoLoginCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, IOptions<AuthSecurityOptions>? securityOptions = null, IOptions<SsoOptions>? ssoOptions = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _securityOptions = securityOptions?.Value ?? new AuthSecurityOptions();
        _ssoOptions = ssoOptions?.Value ?? new SsoOptions();
        _sessionRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<UserSession, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理单点登录命令。
    /// </summary>
    /// <param name="command">单点登录命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录结果。</returns>
    public async Task<IResult<LoginResult>> HandleAsync(SsoLoginCommand command, CancellationToken cancellationToken = default)
    {
        if (!_ssoOptions.Enabled || string.IsNullOrWhiteSpace(_ssoOptions.SharedSecret))
        {
            return Result<LoginResult>.Fail("SSO 未启用。", "SSO_DISABLED");
        }

        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result<LoginResult>.Fail("SSO 令牌不能为空。", "SSO_TOKEN_REQUIRED");
        }

        if (!TryParseToken(command.Token, _ssoOptions.SharedSecret, _ssoOptions.TokenLifetimeMinutes, _timeProvider.UtcNow, out string userId))
        {
            return Result<LoginResult>.Fail("SSO 令牌无效。", "SSO_TOKEN_INVALID");
        }

        UserAccount? account = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (account == null)
        {
            return Result<LoginResult>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        if (account.Status != UserStatus.Active)
        {
            return Result<LoginResult>.Fail("账号已禁用。", "USER_DISABLED");
        }

        DateTime now = _timeProvider.UtcNow;
        string sessionVersion = await _sessionVersionStore.GetOrCreateAsync(userId, cancellationToken);
        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        UserSession session = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            TokenSalt = string.Empty,
            SessionVersion = sessionVersion,
            ExpiresAtUtc = now.AddHours(_securityOptions.SessionLifetimeHours),
            UserAgent = command.UserAgent,
            ClientIp = command.ClientIp,
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _sessionRepository.AddAsync(session, cancellationToken);

        IReadOnlyCollection<string> roles = DeserializeRoles(account.Roles);
        return Result<LoginResult>.Success(new LoginResult(userId, token, session.ExpiresAtUtc, roles, sessionVersion));
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes);
    }

    private static bool TryParseToken(string token, string secret, int ttlMinutes, DateTime now, out string userId)
    {
        userId = string.Empty;
        string raw = token;
        if (TryBase64Decode(token, out string decoded))
        {
            raw = decoded;
        }

        string[] parts = raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3)
        {
            return false;
        }

        string candidateUserId = parts[0];
        if (!long.TryParse(parts[1], out long timestamp))
        {
            return false;
        }

        DateTime issuedAt = DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
        if (issuedAt > now || now - issuedAt > TimeSpan.FromMinutes(ttlMinutes))
        {
            return false;
        }

        string signature = parts[2];
        string expected = ComputeSignature(secret, $"{candidateUserId}|{parts[1]}");
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(signature),
                Encoding.UTF8.GetBytes(expected)))
        {
            return false;
        }

        userId = candidateUserId;
        return true;
    }

    private static bool TryBase64Decode(string input, out string decoded)
    {
        decoded = string.Empty;
        try
        {
            byte[] bytes = Convert.FromBase64String(input);
            decoded = Encoding.UTF8.GetString(bytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ComputeSignature(string secret, string payload)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(secret);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);
        using var hmac = new HMACSHA256(keyBytes);
        byte[] hash = hmac.ComputeHash(payloadBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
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



