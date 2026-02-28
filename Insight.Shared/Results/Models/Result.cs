namespace Insight.Shared.Results.Models
{
    /// <summary>
    /// 成功结果实现类。
    /// </summary>
    public class SuccessResult : Abstracts.ResultBase
    {
        /// <summary>
        /// 初始化成功结果实例。
        /// </summary>
        public SuccessResult() : base(true) { }
    }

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
        public FailureResult(string errorMessage, string? errorCode = null)
            : base(false, errorMessage, errorCode) { }
    }

    /// <summary>
    /// 泛型结果实现类。
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public class Result<T> : Abstracts.ResultBase, Interfaces.IResult<T>
    {
        /// <summary>
        /// 结果值。
        /// </summary>
        public T? Value { get; }

        /// <summary>
        /// 初始化泛型结果实例。
        /// </summary>
        /// <param name="value">数据值</param>
        /// <param name="isSuccess">是否成功</param>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        private Result(T? value, bool isSuccess, string? errorMessage = null, string? errorCode = null)
            : base(isSuccess, errorMessage, errorCode)
        {
            Value = value;
        }

        /// <summary>
        /// 创建成功结果。
        /// </summary>
        /// <param name="value">数据值</param>
        /// <returns>成功结果</returns>
        public static Result<T> Success(T? value)
        {
            return new Result<T>(value, true);
        }

        /// <summary>
        /// 创建失败结果。
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        /// <returns>失败结果</returns>
        public static new Result<T> Fail(string errorMessage, string? errorCode = null)
        {
            return new Result<T>(default, false, errorMessage, errorCode);
        }

        /// <summary>
        /// 隐式转换为数据值。
        /// </summary>
        public static implicit operator T?(Result<T> result)
        {
            return result.Value;
        }
    }
}
