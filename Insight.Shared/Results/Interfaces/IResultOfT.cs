namespace Insight.Shared.Results.Interfaces;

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
