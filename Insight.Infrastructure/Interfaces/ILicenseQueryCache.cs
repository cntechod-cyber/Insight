using Insight.Application.Models;

namespace Insight.Infrastructure.Interfaces;

/// <summary>
/// 授权查询缓存接口，封装 L1、L2 与布隆过滤器读写逻辑。
/// </summary>
public interface ILicenseQueryCache
{
    /// <summary>
    /// 获取授权摘要，缓存未命中时通过回调从数据源加载并回填缓存。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="sourceFactory">数据源加载回调。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>授权摘要；不存在时返回 <c>null</c>。</returns>
    Task<LicenseSummary?> GetOrLoadAsync(
        string licenseKey,
        Func<CancellationToken, Task<LicenseSummary?>> sourceFactory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按授权密钥失效缓存数据。
    /// </summary>
    /// <param name="licenseKey">授权密钥。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task InvalidateAsync(string licenseKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// 将已存在授权摘要写入缓存并标记为存在。
    /// </summary>
    /// <param name="summary">授权摘要。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步操作的任务。</returns>
    Task MarkExistingAsync(LicenseSummary summary, CancellationToken cancellationToken = default);
}
