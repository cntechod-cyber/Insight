namespace Insight.Infrastructure.Options;

/// <summary>
/// 缓存提供程序设置。
/// </summary>
public class CachingProviderSettings
{
    /// <summary>
    /// 缓存提供程序类型，支持 Memory 或 Redis。
    /// </summary>
    public string Provider { get; set; } = "Memory";

    /// <summary>
    /// Redis 连接字符串。
    /// </summary>
    public string? RedisConnectionString { get; set; }
}
