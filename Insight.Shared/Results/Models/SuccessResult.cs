namespace Insight.Shared.Results.Models;

/// <summary>
/// 成功結果實現類。
/// </summary>
public class SuccessResult : Abstracts.ResultBase
{
    /// <summary>
    /// 初始化成功結果實例。
    /// </summary>
    public SuccessResult() : base(true) { }
}
