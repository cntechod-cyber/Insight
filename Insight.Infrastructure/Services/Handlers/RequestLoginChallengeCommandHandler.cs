using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Models;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Data;
using Insight.Models.Entities;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Cryptography;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace Insight.Infrastructure.Services.Handlers;

/// <summary>
/// 类型定义。
/// </summary>
public sealed class RequestLoginChallengeCommandHandler : ICommandHandler<RequestLoginChallengeCommand, LoginChallengeResult>
{
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly AppDbContext _dbContext;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly AuthSecurityOptions _options;
    /// <summary>
    /// 私有字段。
    /// </summary>
    private readonly IRepository<LoginChallenge, int> _challengeRepository;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public RequestLoginChallengeCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _challengeRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<LoginChallenge, int>();
    }

    /// <summary>
    /// 方法定义。
    /// </summary>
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
        if (!userExists)
        {
            return Result<LoginChallengeResult>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        string code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        string codeHash = HashHelper.Sha256(code);
        DateTime now = DateTime.UtcNow;
        LoginChallenge entity = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            CodeHash = codeHash,
            ExpiresAtUtc = now.AddMinutes(_options.CaptchaExpiresMinutes),
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _challengeRepository.AddAsync(entity, cancellationToken);

        return Result<LoginChallengeResult>.Success(new LoginChallengeResult(userId, token, code, entity.ExpiresAtUtc));
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToBase64String(bytes);
    }
}
