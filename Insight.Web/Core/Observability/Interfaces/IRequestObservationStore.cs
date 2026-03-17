using Insight.Web.Core.Observability.Models;

namespace Insight.Web.Core.Observability.Interfaces;

/// <summary>
/// 请求观测存储接口。
/// </summary>
public interface IRequestObservationStore
{
    /// <summary>
    /// 记录一条请求观测。
    /// </summary>
    /// <param name="observation">请求观测对象。</param>
    void Record(RequestObservation observation);

    /// <summary>
    /// 获取指定时间之后的请求观测列表。
    /// </summary>
    /// <param name="sinceUtc">起始 UTC 时间。</param>
    /// <returns>请求观测列表。</returns>
    IReadOnlyCollection<RequestObservation> GetSince(DateTime sinceUtc);
}
