namespace Insight.Application.Core.Messaging.Commands;

/// <summary>
/// 基础命令模型，提供请求标识。
/// </summary>
public abstract class BaseCommand
{
    /// <summary>
    /// 请求标识，用于链路追踪与幂等键构造。
    /// </summary>
    public string RequestId { get; init; } = Guid.NewGuid().ToString("N");
}


