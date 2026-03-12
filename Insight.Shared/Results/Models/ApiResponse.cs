using System.Text.Json.Serialization;

namespace Insight.Shared.Results.Models;

/// <summary>
/// 统一 API 响应模型。
/// </summary>
public sealed class ApiResponse
{
    /// <summary>
    /// 响应是否成功。
    /// </summary>
    public bool Success { get; init; }

    [JsonIgnore]
    /// <summary>
    /// 错误码。
    /// </summary>
    public string? Code => Error?.Code;

    [JsonIgnore]
    /// <summary>
    /// 错误消息。
    /// </summary>
    public string Message => Error?.Message ?? string.Empty;

    /// <summary>
    /// 调用链追踪标识。
    /// </summary>
    public string TraceId { get; init; } = string.Empty;

    /// <summary>
    /// 响应时间戳（UTC）。
    /// </summary>
    public DateTime Timestamp { get; init; }

    /// <summary>
    /// 响应数据。
    /// </summary>
    public object? Data { get; init; }

    /// <summary>
    /// 错误信息。
    /// </summary>
    public ApiError? Error { get; init; }

    [JsonIgnore]
    /// <summary>
    /// 错误详情列表。
    /// </summary>
    public IReadOnlyList<string>? Errors => Error?.Details;

    /// <summary>
    /// 创建成功响应。
    /// </summary>
    /// <param name="traceId">追踪标识</param>
    /// <param name="data">响应数据</param>
    /// <param name="message">响应消息</param>
    /// <returns>成功响应</returns>
    public static ApiResponse Ok(string traceId, object? data = null, string message = "success")
    {
        return new ApiResponse
        {
            Success = true,
            TraceId = traceId,
            Data = data,
            Timestamp = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow
        };
    }

    /// <summary>
    /// 创建失败响应。
    /// </summary>
    /// <param name="traceId">追踪标识</param>
    /// <param name="message">响应消息</param>
    /// <param name="code">错误码</param>
    /// <param name="errors">错误列表</param>
    /// <returns>失败响应</returns>
    public static ApiResponse Fail(string traceId, string message, string? code = null, IReadOnlyList<string>? errors = null)
    {
        return new ApiResponse
        {
            Success = false,
            TraceId = traceId,
            Timestamp = global::Insight.Shared.Time.Implementations.SystemTimeProvider.Instance.UtcNow,
            Error = new ApiError
            {
                Code = code ?? "INTERNAL_ERROR",
                Message = message,
                Details = errors
            }
        };
    }
}
