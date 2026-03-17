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
/// 请求重置密码命令处理器。
/// </summary>
public sealed class RequestPasswordResetCommandHandler : ICommandHandler<RequestPasswordResetCommand, PasswordResetTokenResult>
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
    /// 密码重置令牌仓储。
    /// </summary>
    private readonly IRepository<PasswordResetToken, int> _resetTokenRepository;
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化请求重置密码命令处理器。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="options">认证安全配置。</param>
    public RequestPasswordResetCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null, ITimeProvider? timeProvider = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _resetTokenRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<PasswordResetToken, int>();
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 处理请求重置密码命令。
    /// </summary>
    /// <param name="command">请求重置密码命令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>重置令牌结果。</returns>
    public async Task<IResult<PasswordResetTokenResult>> HandleAsync(RequestPasswordResetCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<PasswordResetTokenResult>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string userId = command.UserId.Trim();
        DateTime now = _timeProvider.UtcNow;
        DateTime expiresAtUtc = now.AddMinutes(_options.ResetTokenMinutes);
        bool userExists = await _dbContext.UserAccounts.AnyAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (!userExists)
        {
            // 防止通过该接口枚举用户是否存在。
            return Result<PasswordResetTokenResult>.Success(new PasswordResetTokenResult(userId, string.Empty, expiresAtUtc));
        }

        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        PasswordResetToken entity = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            TokenSalt = string.Empty,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _resetTokenRepository.AddAsync(entity, cancellationToken);

        string tokenForResponse = _options.ExposeSensitiveAuthArtifactsInResponse ? token : string.Empty;
        return Result<PasswordResetTokenResult>.Success(new PasswordResetTokenResult(userId, tokenForResponse, entity.ExpiresAtUtc));
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes);
    }
}



