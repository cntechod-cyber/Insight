namespace Insight.Shared.Results.Abstracts
{
    /// <summary>
    /// 操作结果基类。
    /// </summary>
    public abstract class ResultBase : Interfaces.IResult
    {
        /// <inheritdoc/>
        public bool IsSuccess { get; }

        /// <inheritdoc/>
        public string? ErrorMessage { get; }

        /// <inheritdoc/>
        public string? ErrorCode { get; }

        /// <summary>
        /// 初始化结果实例。
        /// </summary>
        /// <param name="isSuccess">是否成功</param>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        protected ResultBase(bool isSuccess, string? errorMessage = null, string? errorCode = null)
        {
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
            ErrorCode = errorCode;
        }

        /// <summary>
        /// 创建成功结果。
        /// </summary>
        /// <returns>成功结果</returns>
        public static ResultBase Success()
        {
            return new Insight.Shared.Results.Models.SuccessResult();
        }

        /// <summary>
        /// 创建失败结果。
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        /// <returns>失败结果</returns>
        public static ResultBase Fail(string errorMessage, string? errorCode = null)
        {
            return new Insight.Shared.Results.Models.FailureResult(errorMessage, errorCode);
        }
    }
}
