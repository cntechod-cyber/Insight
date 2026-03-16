namespace Insight.Infrastructure.Core.Caching.Options;

/// <summary>
/// 缓存提供程序设置。
/// </summary>
public sealed class CachingProviderSettings
{
    /// <summary>
    /// 缓存提供程序类型，支持 `Memory` 或 `Redis`。
    /// </summary>
    public string Provider { get; set; } = "Memory";

    /// <summary>
    /// Redis 连接字符串。
    /// </summary>
    public string? RedisConnectionString { get; set; }

    /// <summary>
    /// 布隆过滤器位图大小。
    /// </summary>
    public int BloomFilterSize { get; set; } = 131072;

    /// <summary>
    /// 布隆过滤器哈希函数数量。
    /// </summary>
    public int BloomFilterHashCount { get; set; } = 3;
}


