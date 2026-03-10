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
public sealed class RequestPasswordResetCommandHandler : ICommandHandler<RequestPasswordResetCommand, PasswordResetTokenResult>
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
    private readonly IRepository<PasswordResetToken, int> _resetTokenRepository;

    /// <summary>
    /// 方法定义。
    /// </summary>
    public RequestPasswordResetCommandHandler(AppDbContext dbContext, IUnitOfWork unitOfWork, IOptions<AuthSecurityOptions>? options = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _options = options?.Value ?? new AuthSecurityOptions();
        _resetTokenRepository = (unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).GetRepository<PasswordResetToken, int>();
    }

    /// <summary>
    /// 方法定义。
    /// </summary>
    public async Task<IResult<PasswordResetTokenResult>> HandleAsync(RequestPasswordResetCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            return Result<PasswordResetTokenResult>.Fail("用户标识不能为空。", "USER_ID_REQUIRED");
        }

        string userId = command.UserId.Trim();
        bool userExists = await _dbContext.UserAccounts.AnyAsync(
            item => item.UserId == userId && !item.IsDeleted,
            cancellationToken);
        if (!userExists)
        {
            return Result<PasswordResetTokenResult>.Fail("用户不存在。", "USER_NOT_FOUND");
        }

        DateTime now = DateTime.UtcNow;
        string token = CreateToken();
        string tokenHash = HashHelper.Sha256(token);
        PasswordResetToken entity = new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            TokenSalt = string.Empty,
            ExpiresAtUtc = now.AddMinutes(_options.ResetTokenMinutes),
            CreatedAt = now,
            CreatedBy = "system"
        };
        await _resetTokenRepository.AddAsync(entity, cancellationToken);

        return Result<PasswordResetTokenResult>.Success(new PasswordResetTokenResult(userId, token, entity.ExpiresAtUtc));
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes);
    }
}
