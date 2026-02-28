namespace Insight.Shared.Results.Interfaces
{
    /// <summary>
    /// 操作结果接口，定义操作结果的标准结构。
    /// </summary>
    public interface IResult
    {
        /// <summary>
        /// 操作是否成功。
        /// </summary>
        bool IsSuccess { get; }

        /// <summary>
        /// 错误消息，如果操作成功则为 null。
        /// </summary>
        string? ErrorMessage { get; }

        /// <summary>
        /// 错误代码。
        /// </summary>
        string? ErrorCode { get; }
    }

    /// <summary>
    /// 带数据的结果接口。
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    public interface IResult<out T> : IResult
    {
        /// <summary>
        /// 数据值。
        /// </summary>
        T? Value { get; }
    }
}
