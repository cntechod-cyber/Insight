using Insight.Application.Core.Interfaces;
using Insight.Infrastructure.Core.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Insight.Infrastructure.Modules.SystemManagement.Services;

/// <summary>
/// 管理员密钥校验服务。
/// </summary>
public class AdminKeyService : IAdminKeyService
{
    /// <summary>
    /// PBKDF2 迭代次数。
    /// </summary>
    private const int IterationCount = 310000;

    /// <summary>
    /// 哈希字节长度。
    /// </summary>
    private const int HashByteLength = 32;

    /// <summary>
    /// 数据库上下文。
    /// </summary>
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// 初始化管理员密钥校验服务实例。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    public AdminKeyService(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <summary>
    /// 验证管理员密钥是否有效。
    /// </summary>
    /// <param name="adminKey">管理员密钥明文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否有效。</returns>
    public async Task<bool> ValidateAsync(string adminKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(adminKey))
        {
            return false;
        }

        // 仅查询活跃且未过期的密钥
        var now = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow;
        var activeKeys = await _dbContext.AdminKeys
            .Where(x => !x.IsRevoked && x.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        // 在内存中验证哈希，避免数据库层可能的盲注攻击
        foreach (var item in activeKeys)
        {
            if (Verify(adminKey, item.Salt, item.KeyHash))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 使用 PBKDF2 验证哈希。
    /// </summary>
    private static bool Verify(string plainText, string saltBase64, string hashBase64)
    {
        try
        {
            byte[] saltBytes = Convert.FromBase64String(saltBase64);
            byte[] expectedHash = Convert.FromBase64String(hashBase64);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                plainText,
                saltBytes,
                IterationCount,
                HashAlgorithmName.SHA256,
                HashByteLength);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}



