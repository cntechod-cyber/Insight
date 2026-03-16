namespace Insight.Application.Core.Models;

/// <summary>
/// 限流窗口状态模型。
/// </summary>
/// <param name="Count">窗口内请求次数</param>
/// <param name="WindowStartUtc">窗口开始时间</param>
public sealed record RateLimitState(int Count, DateTime WindowStartUtc);


