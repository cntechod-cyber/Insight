namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 系统恢复命令响应模型。
/// </summary>
/// <param name="operationId">操作标识。</param>
/// <param name="message">响应消息。</param>
/// <param name="recoveredAtUtc">恢复完成时间（UTC）。</param>
public sealed record SystemRecoverResult(string OperationId, string Message, DateTime RecoveredAtUtc);


