using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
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

namespace Insight.Infrastructure.Modules.Auth.Handlers;

/// <summary>
/// 用户登录命令处理器。
/// </summary>
public sealed class LoginUserCommandHandler : ICommandHandler<LoginUserCommand, LoginResult>
{
    /// <summary>
    /// 数据库上下文，用于读取用户与会话信息。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 权限会话版本存储，用于生成会话版本。
    /// </summary>
    private readonly IUserPermissionSessionVersionStore _sessionVersionStore;

    /// <summary>
    /// 认证安全配置。
    /// </summary>
    private readonly AuthSecurityOptions _options;

    /// <summary>
    /// 用户仓储。
    /// </summary>
    private readonly IRepository<UserAccount, int> _userRepository;

    /// <summary>
    /// 会话仓储。
    /// </summary>
    private readonly IRepository<UserSession, int> _sessionRepository;

    /// <summary>
    /// 登录挑战仓储。
    /// </summary>
    private readonly IRepository<LoginChallenge, int> _challengeRepository;

    /// <summary>
    /// 时间提供器，用于统一处理登录时间。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 系统保护信号接收接口。
    /// </summary>
    private readonly ISystemProtectionSignalSink? _systemProtectionSignalSink;

    /// <summary>
    /// 初始化用户登录命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="sessionVersionStore">权限会话版本存储。</param>
    /// <param name="options">认证安全配置。</param>
    /// <param name="timeProvider">时间提供器。</param>
    /// <param name="systemProtectionSignalSink">系统保护信号接收接口。</param>
    public LoginUserCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IUserPermissionSessionVersionStore sessionVersionStore, IOptions<AuthSecurityOptions>? options = null, ITimeProvider? timeProvider = null, ISystemProtectionSignalSink? systemProtectionSignalSink = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _sessionVersionStore = sessionVersionStore ?? throw new ArgumentNullException(nameof(sessionVersionStore));
        _options = options?.Value ?? new AuthSecurityOptions();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
        _systemProtectionSignalSink = systemProtectionSignalSink;
        IUnitOfWork resolvedUnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _userRepository = resolvedUnitOfWork.GetRepository<UserAccount, int>();
        _sessionRepository = resolvedUnitOfWork.GetRepository<UserSession, int>();
        _challengeRepository = resolvedUnitOfWork.GetRepository<LoginChallenge, int>();
    }

    /// <summary>
    /// 处理用户登录命令。
    /// </summary>
    /// <param name="command">登录命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录结果。</returns>
    public async Task<IResult<LoginResult>> HandleAsync(LoginUserCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId) || string.IsNullOrWhiteSpace(command.Password))
        {
            return Result<LoginResult>.Fail("账号或密码不能为空。", "LOGIN_REQUIRED");
        }

        string userId = command.UserId.Trim();
        UserAccount? account = await _dbContext.UserAccounts.FirstOrDefaultAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (account == null)
        {
            return Result<LoginResult>.Fail("账号或密码错误。", "LOGIN_FAILED");
        }

        if (account.Status != UserStatus.Active)
        {
            return Result<LoginResult>.Fail("账号已禁用。", "USER_DISABLED");
        }

        DateTime now = _timeProvider.UtcNow;
        if (account.LockedUntilUtc.HasValue && account.LockedUntilUtc.Value > now)
        {
            await ReportProtectionSignalAsync("login_locked_user", "检测到被锁定账号仍在尝试登录。", SystemProtectionMode.ReadOnlyDegraded, 2, cancellationToken);
            return Result<LoginResult>.Fail("账号已锁定。", "USER_LOCKED");
        }

        if (_options.RequireCaptchaAfterFailures > 0 && account.FailedLoginCount >= _options.RequireCaptchaAfterFailures)
        {
            if (!await ValidateChallengeAsync(account.UserId, command.CaptchaToken, command.CaptchaCode, cancellationToken))
            {
                await ReportProtectionSignalAsync("captcha_invalid", "登录验证码校验失败。", SystemProtectionMode.ReadOnlyDegraded, 3, cancellationToken);
                return Result<LoginResult>.Fail("验证码无效。", "CAPTCHA_INVALID");
            }
        }

        if (string.IsNullOrWhiteSpace(account.PasswordHash) || string.IsNullOrWhiteSpace(account.PasswordSalt))
        {
            return Result<LoginResult>.Fail("账号未设置密码。", "PASSWORD_NOT_SET");
        }

        bool passwordOk = HashHelper.VerifyPassword(command.Password, account.PasswordSalt, account.PasswordHash);
        if (!passwordOk)
        {
            account.FailedLoginCount += 1;
            if (account.FailedLoginCount >= _options.MaxFailedLoginAttempts)
            {
                account.LockedUntilUtc = now.AddMinutes(_options.LockoutMinutes);
                await ReportProtectionSignalAsync("login_lockout", "登录失败次数达到锁定阈值。", SystemProtectionMode.ReadOnlyDegraded, 1, cancellationToken);
            }
            else
            {
                await ReportProtectionSignalAsync("login_failed", "登录密码校验失败。", SystemProtectionMode.ReadOnlyDegraded, _options.MaxFailedLoginAttempts, cancellationToken);
            }

            account.UpdatedAt = now;
            account.UpdatedBy = "system";
            await _userRepository.UpdateAsync(account, cancellationToken);
            return Result<LoginResult>.Fail("账号或密码错误。", "LOGIN_FAILED");
        }

        bool anomalousLoginDetected = await IsAnomalousLoginAttemptAsync(account.UserId, command.ClientIp, command.UserAgent, cancellationToken);
        if (anomalousLoginDetected)
        {
            if (string.IsNullOrWhiteSpace(command.CaptchaToken) || string.IsNullOrWhiteSpace(command.CaptchaCode))
            {
                await ReportProtectionSignalAsync("anomalous_login", "检测到异常登录，要求验证码挑战。", SystemProtectionMode.ReadOnlyDegraded, 2, cancellationToken);
                return Result<LoginResult>.Fail("检测到异常登录，请先完成验证码校验。", "ANOMALOUS_LOGIN_CHALLENGE_REQUIRED");
            }

            if (!await ValidateChallengeAsync(account.UserId, command.CaptchaToken, command.CaptchaCode, cancellationToken))
            {
                await ReportProtectionSignalAsync("anomalous_login_captcha_invalid", "异常登录场景下验证码校验失败。", SystemProtectionMode.ReadOnlyDegraded, 2, cancellationToken);
                return Result<LoginResult>.Fail("验证码无效。", "CAPTCHA_INVALID");
            }
        }

        account.FailedLoginCount = 0;
        account.LockedUntilUtc = null;
        account.LastLoginAtUtc = now;
        account.UpdatedAt = now;
        account.UpdatedBy = "system";

        if (!string.IsNullOrWhiteSpace(command.CaptchaToken))
        {
            await ConsumeChallengeAsync(account.UserId, command.CaptchaToken, cancellationToken);
        }

        string sessionVersion = await _sessionVersionStore.GetOrCreateAsync(userId, cancellationToken);
        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        UserSession session = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            TokenSalt = string.Empty,
            SessionVersion = sessionVersion,
            ExpiresAtUtc = now.AddHours(_options.SessionLifetimeHours),
            UserAgent = command.UserAgent,
            ClientIp = command.ClientIp,
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _userRepository.UpdateAsync(account, cancellationToken);
        await _sessionRepository.AddAsync(session, cancellationToken);

        IReadOnlyCollection<string> roles = DeserializeRoles(account.Roles);
        LoginResult result = new(userId, token, session.ExpiresAtUtc, roles, sessionVersion);
        return Result<LoginResult>.Success(result);
    }

    /// <summary>
    /// 创建会话令牌。
    /// </summary>
    /// <returns>会话令牌。</returns>
    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// 反序列化角色列表。
    /// </summary>
    /// <param name="serializedRoles">序列化角色文本。</param>
    /// <returns>角色集合。</returns>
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

    /// <summary>
    /// 判断是否为异常登录尝试。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="clientIp">客户端 IP。</param>
    /// <param name="userAgent">用户代理。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否为异常登录尝试。</returns>
    private async Task<bool> IsAnomalousLoginAttemptAsync(string userId, string? clientIp, string? userAgent, CancellationToken cancellationToken)
    {
        string? normalizedClientIp = clientIp?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedClientIp))
        {
            return false;
        }

        UserSession? latestSession = await _dbContext.UserSessions
            .Where(item => item.UserId == userId && item.RevokedAtUtc == null)
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestSession == null || string.IsNullOrWhiteSpace(latestSession.ClientIp))
        {
            return false;
        }

        bool ipChanged = !string.Equals(latestSession.ClientIp.Trim(), normalizedClientIp, StringComparison.OrdinalIgnoreCase);
        if (!ipChanged)
        {
            return false;
        }

        string currentGeoBucket = ResolveGeoBucket(normalizedClientIp);
        string latestGeoBucket = ResolveGeoBucket(latestSession.ClientIp);
        bool geoChanged = string.IsNullOrWhiteSpace(currentGeoBucket)
            || string.IsNullOrWhiteSpace(latestGeoBucket)
            || !string.Equals(currentGeoBucket, latestGeoBucket, StringComparison.OrdinalIgnoreCase);

        string currentDeviceFingerprint = BuildDeviceFingerprint(userAgent);
        string latestDeviceFingerprint = BuildDeviceFingerprint(latestSession.UserAgent);
        bool hasComparableFingerprint = !string.IsNullOrWhiteSpace(currentDeviceFingerprint)
            && !string.IsNullOrWhiteSpace(latestDeviceFingerprint);
        bool deviceFingerprintChanged = hasComparableFingerprint
            && !string.Equals(currentDeviceFingerprint, latestDeviceFingerprint, StringComparison.OrdinalIgnoreCase);

        if (hasComparableFingerprint)
        {
            return geoChanged && deviceFingerprintChanged;
        }

        return geoChanged;
    }

    /// <summary>
    /// 构建设备指纹。
    /// </summary>
    /// <param name="userAgent">用户代理。</param>
    /// <returns>设备指纹。</returns>
    private static string BuildDeviceFingerprint(string? userAgent)
    {
        string normalized = userAgent?.Trim() ?? string.Empty;
        return string.IsNullOrWhiteSpace(normalized)
            ? string.Empty
            : HashHelper.Sha256(normalized.ToLowerInvariant());
    }

    /// <summary>
    /// 解析地理桶标识。
    /// </summary>
    /// <param name="clientIp">客户端 IP。</param>
    /// <returns>地理桶标识。</returns>
    private static string ResolveGeoBucket(string? clientIp)
    {
        string normalized = clientIp?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        if (normalized.Contains('.'))
        {
            string[] segments = normalized.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length >= 2)
            {
                return $"{segments[0]}.{segments[1]}";
            }
        }

        if (normalized.Contains(':'))
        {
            string[] segments = normalized.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length >= 4)
            {
                return string.Join(':', segments.Take(4));
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 校验登录挑战。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="token">挑战令牌。</param>
    /// <param name="code">挑战验证码。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否校验通过。</returns>
    private async Task<bool> ValidateChallengeAsync(string userId, string? token, string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        string tokenHash = HashHelper.Sha256(token.Trim());
        string codeHash = HashHelper.Sha256(code.Trim());
        DateTime now = _timeProvider.UtcNow;
        LoginChallenge? challenge = await _dbContext.LoginChallenges.FirstOrDefaultAsync(
            item => item.UserId == userId && item.TokenHash == tokenHash && item.ConsumedAtUtc == null,
            cancellationToken);
        if (challenge == null || challenge.ExpiresAtUtc <= now)
        {
            return false;
        }

        return string.Equals(challenge.CodeHash, codeHash, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 消费登录挑战。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="token">挑战令牌。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ConsumeChallengeAsync(string userId, string token, CancellationToken cancellationToken)
    {
        string tokenHash = HashHelper.Sha256(token.Trim());
        DateTime now = _timeProvider.UtcNow;
        List<LoginChallenge> challenges = await _dbContext.LoginChallenges
            .Where(item => item.UserId == userId && item.TokenHash == tokenHash && item.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (LoginChallenge challenge in challenges)
        {
            challenge.ConsumedAtUtc = now;
            challenge.UpdatedAt = now;
            challenge.UpdatedBy = "system";
            await _challengeRepository.UpdateAsync(challenge, cancellationToken);
        }
    }

    /// <summary>
    /// 上报登录相关的系统保护信号。
    /// </summary>
    /// <param name="signalName">信号名称。</param>
    /// <param name="reason">信号原因。</param>
    /// <param name="mode">建议保护模式。</param>
    /// <param name="threshold">触发阈值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    private async Task ReportProtectionSignalAsync(string signalName, string reason, SystemProtectionMode mode, int threshold, CancellationToken cancellationToken)
    {
        if (_systemProtectionSignalSink == null)
        {
            return;
        }

        await _systemProtectionSignalSink.ReportAsync(
            new SystemProtectionSignal(
                "login",
                signalName,
                reason,
                mode,
                threshold,
                _timeProvider.UtcNow),
            cancellationToken);
    }
}
