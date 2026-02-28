namespace Insight.Shared.Results.Models
{
    /// <summary>
    /// 失败结果实现类。
    /// </summary>
    public class FailureResult : Abstracts.ResultBase
    {
        /// <summary>
        /// 初始化失败结果实例。
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        public FailureResult(string errorMessage, string? errorCode = null) : base(false, errorMessage, errorCode) { }
    }
}
