using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Models;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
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
/// 登录挑战请求命令处理器。
/// </summary>
public sealed class RequestLoginChallengeCommandHandler : ICommandHandler<RequestLoginChallengeCommand, LoginChallengeResult>
{
    /// <summary>
    /// 数据库上下文，用于读取用户数据。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 认证安全配置。
    /// </summary>
    private readonly AuthSecurityOptions _options;
    /// <summary>
    /// 登录挑战仓储。
    /// </summary>
    private readonly IRepository<LoginChallenge, int> _challengeRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化登录挑战请求处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="options">认证安全配置。</param>
    public RequestLoginChallengeCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _challengeRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<LoginChallenge, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理登录挑战请求命令。
    /// </summary>
    /// <param name="command">登录挑战请求命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录挑战结果。</returns>
    public async Task<IResult<LoginChallengeResult>> HandleAsync(RequestLoginChallengeCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<LoginChallengeResult>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string userId = command.UserId.Trim();
        bool userExists = await _dbContext.UserAccounts.AnyAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        DateTime now = _timeProvider.UtcNow;
        DateTime expiresAtUtc = now.AddMinutes(_options.CaptchaExpiresMinutes);
        if (!userExists)
        {
            // 防止通过该接口枚举用户是否存在。
            return Result<LoginChallengeResult>.Success(new LoginChallengeResult(userId, string.Empty, string.Empty, expiresAtUtc));
        }

        string code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        string codeHash = HashHelper.Sha256(code);
        LoginChallenge entity = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            CodeHash = codeHash,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _challengeRepository.AddAsync(entity, cancellationToken);

        string codeForResponse = _options.ExposeSensitiveAuthArtifactsInResponse ? code : string.Empty;
        return Result<LoginChallengeResult>.Success(new LoginChallengeResult(userId, token, codeForResponse, entity.ExpiresAtUtc));
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToBase64String(bytes);
    }
}



