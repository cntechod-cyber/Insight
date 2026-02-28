namespace Insight.Shared.Cache.Interfaces
{
    /// <summary>
    /// 缓存服务接口，定义缓存操作的标准方法。
    /// </summary>
    public interface ICacheService
    {
        /// <summary>
        /// 异步获取缓存中的值。
        /// </summary>
        /// <typeparam name="T">缓存值的类型</typeparam>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>缓存值，如果不存在则返回 default(T)</returns>
        Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步设置缓存值。
        /// </summary>
        /// <typeparam name="T">缓存值的类型</typeparam>
        /// <param name="key">缓存键</param>
        /// <param name="value">缓存值</param>
        /// <param name="expiry">过期时间，可选</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步移除缓存项。
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task RemoveAsync(string key, CancellationToken cancellationToken = default);

        /// <summary>
        /// 异步检查缓存键是否存在。
        /// </summary>
        /// <param name="key">缓存键</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>如果存在返回 true，否则返回 false</returns>
        Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
    }
}
