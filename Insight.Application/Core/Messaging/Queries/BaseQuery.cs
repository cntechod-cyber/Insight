namespace Insight.Application.Core.Messaging.Queries;

/// <summary>
/// 基础查询模型，提供请求标识。
/// </summary>
public abstract class BaseQuery
{
    /// <summary>
    /// 请求标识，用于链路追踪。
    /// </summary>
    public string RequestId { get; init; } = Guid.NewGuid().ToString("N");
}


