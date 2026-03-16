namespace Insight.Application.Modules.SystemManagement.Interfaces;

/// <summary>
/// 管理员密钥校验服务接口。
/// </summary>
public interface IAdminKeyService
{
    /// <summary>
    /// 验证管理员密钥是否有效。
    /// </summary>
    /// <param name="adminKey">管理员密钥明文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否有效。</returns>
    Task<bool> ValidateAsync(string adminKey, CancellationToken cancellationToken = default);
}


