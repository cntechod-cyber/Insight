using Insight.Shared.Results.Models;

namespace Insight.Web.Core.Extensions;

/// <summary>
/// API响应工厂类，用于快速创建成功或失败的API响应
/// </summary>
public static class ApiResponseFactory
{
    /// <summary>
    /// 创建成功的API响应
    /// </summary>
    /// <param name="traceId">请求跟踪ID</param>
    /// <param name="data">返回的数据对象</param>
    /// <param name="message">成功消息，默认为"ok"</param>
    /// <returns>成功的API响应实例</returns>
    public static ApiResponse Success(string traceId, object? data = null, string message = "ok")
    {
        return ApiResponse.Ok(traceId, data, message);
    }

    /// <summary>
    /// 创建失败的API响应
    /// </summary>
    /// <param name="traceId">请求跟踪ID</param>
    /// <param name="message">错误消息</param>
    /// <param name="code">错误代码，可选</param>
    /// <param name="errors">详细错误列表，可选</param>
    /// <returns>失败的API响应实例</returns>
    public static ApiResponse Failure(string traceId, string message, string? code = null, IReadOnlyList<string>? errors = null)
    {
        return ApiResponse.Fail(traceId, message, code, errors);
    }
}


