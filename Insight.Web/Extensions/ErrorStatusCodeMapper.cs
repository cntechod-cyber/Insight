namespace Insight.Web.Extensions;

/// <summary>
/// 错误码到 HTTP 状态码的映射器
/// </summary>
public static class ErrorStatusCodeMapper
{
    /// <summary>
    /// 根据错误码返回对应的 HTTP 状态码
    /// </summary>
    /// <param name="errorCode">错误码字符串</param>
    /// <returns>对应的 HTTP 状态码</returns>
    public static int Map(string? errorCode)
    {
        return errorCode switch
        {
            "UNAUTHORIZED" => 401,      // 未授权
            "FORBIDDEN" => 403,         // 禁止访问
            "TOO_MANY_REQUESTS" => 429, // 请求过多
            "INTERNAL_ERROR" => 500,    // 服务器内部错误
            _ => 400                     // 默认返回 400 错误请求
        };
    }
}
