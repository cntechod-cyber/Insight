using System.Security.Cryptography;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Insight.Web.Services;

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

        DateTime now = DateTime.UtcNow;
        var activeKeys = await _dbContext.AdminKeys
            .Where(x => !x.IsRevoked && x.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var item in activeKeys)
        {
            if (Verify(adminKey, item.Salt, item.KeyHash))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Verify(string plainText, string saltBase64, string hashBase64)
    {
        byte[] saltBytes;
        byte[] expectedHash;

        try
        {
            saltBytes = Convert.FromBase64String(saltBase64);
            expectedHash = Convert.FromBase64String(hashBase64);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            plainText,
            saltBytes,
            IterationCount,
            HashAlgorithmName.SHA256,
            HashByteLength);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
