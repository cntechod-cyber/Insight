namespace Insight.Application.Interfaces;

/// <summary>
/// 客户端 IP 访问器接口。
/// </summary>
public interface IClientIpAccessor
{
    /// <summary>
    /// 当前请求对应的客户端 IP。
    /// </summary>
    string? ClientIp { get; }
}
