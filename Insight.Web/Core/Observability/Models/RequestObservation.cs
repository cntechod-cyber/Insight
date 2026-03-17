namespace Insight.Web.Core.Observability.Models;

/// <summary>
/// 请求观测模型。
/// </summary>
/// <param name="ClientIp">客户端 IP。</param>
/// <param name="Path">请求路径。</param>
/// <param name="Method">请求方法。</param>
/// <param name="StatusCode">响应状态码。</param>
/// <param name="UserAgent">用户代理。</param>
/// <param name="ObservedAtUtc">观测时间（UTC）。</param>
public sealed record RequestObservation(string ClientIp, string Path, string Method, int StatusCode, string UserAgent, DateTime ObservedAtUtc);
