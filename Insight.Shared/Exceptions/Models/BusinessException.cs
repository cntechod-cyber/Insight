namespace Insight.Shared.Exceptions.Models
{
    /// <summary>
    /// 业务异常基类，所有业务相关的异常都应继承此类。
    /// </summary>
    public class BusinessException : Exception
    {
        /// <summary>
        /// 错误代码，用于前端识别错误类型。
        /// </summary>
        public string ErrorCode { get; }

        /// <summary>
        /// 额外的错误数据。
        /// </summary>
        public new IDictionary<string, object?> Data { get; }

        /// <summary>
        /// 初始化业务异常实例。
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        public BusinessException(string message, string errorCode = "BUSINESS_ERROR")
            : base(message)
        {
            ErrorCode = errorCode;
            Data = new Dictionary<string, object?>();
        }

        /// <summary>
        /// 初始化业务异常实例。
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        /// <param name="innerException">内部异常</param>
        public BusinessException(string message, string errorCode, Exception innerException)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
            Data = new Dictionary<string, object?>();
        }

        /// <summary>
        /// 初始化业务异常实例。
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        /// <param name="data">额外的错误数据</param>
        public BusinessException(string message, string errorCode, IDictionary<string, object?> data)
            : base(message)
        {
            ErrorCode = errorCode;
            Data = data ?? new Dictionary<string, object?>();
        }
    }
}
