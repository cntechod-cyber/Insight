namespace Insight.Web.Core.Models
{
    /// <summary>
    /// 错误响应模型，用于全局异常处理的 JSON 响应。
    /// </summary>
    public sealed class ErrorResponse
    {
        /// <summary>
        /// 错误消息。
        /// </summary>
        public string Error { get; init; }

        /// <summary>
        /// 错误详情（可选）。
        /// </summary>
        public string? Details { get; init; }

        /// <summary>
        /// 错误码（可选）。
        /// </summary>
        public string? Code { get; init; }

        /// <summary>
        /// 初始化错误响应实例。
        /// </summary>
        /// <param name="error">错误消息</param>
        /// <param name="details">错误详情（可选）</param>
        /// <param name="code">错误码（可选）</param>
        public ErrorResponse(string error, string? details = null, string? code = null)
        {
            Error = error;
            Details = details;
            Code = code;
        }

        /// <summary>
        /// 创建默认错误响应。
        /// </summary>
        public static ErrorResponse Default => new("An unexpected error occurred.");
    }
}



