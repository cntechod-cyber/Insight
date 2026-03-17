using Insight.Web.Core.Observability.Interfaces;
using Insight.Web.Core.Observability.Models;
using Insight.Shared.Time.Implementations;
using Insight.Shared.Time.Interfaces;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Observability.Services;

/// <summary>
/// 基于内存的请求观测存储。
/// </summary>
public sealed class InMemoryRequestObservationStore : IRequestObservationStore
{
    /// <summary>
    /// 请求观测队列。
    /// </summary>
    private readonly Queue<RequestObservation> _observations = new();

    /// <summary>
    /// 并发同步锁对象。
    /// </summary>
    private readonly object _syncRoot = new();

    /// <summary>
    /// 入侵检测配置选项。
    /// </summary>
    private readonly IntrusionDetectionOptions _options;

    /// <summary>
    /// 时间提供器。
    /// </summary>
    private readonly ITimeProvider _timeProvider;

    /// <summary>
    /// 初始化内存请求观测存储实例。
    /// </summary>
    /// <param name="options">入侵检测配置选项。</param>
    /// <param name="timeProvider">时间提供器。</param>
    public InMemoryRequestObservationStore(IOptions<IntrusionDetectionOptions> options, ITimeProvider? timeProvider = null)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? SystemTimeProvider.Instance;
    }

    /// <summary>
    /// 记录一条请求观测。
    /// </summary>
    /// <param name="observation">请求观测对象。</param>
    public void Record(RequestObservation observation)
    {
        if (observation == null)
        {
            throw new ArgumentNullException(nameof(observation));
        }

        lock (_syncRoot)
        {
            _observations.Enqueue(observation);
            PruneExpiredObservations(_timeProvider.UtcNow);
        }
    }

    /// <summary>
    /// 获取指定时间之后的请求观测列表。
    /// </summary>
    /// <param name="sinceUtc">起始 UTC 时间。</param>
    /// <returns>请求观测列表。</returns>
    public IReadOnlyCollection<RequestObservation> GetSince(DateTime sinceUtc)
    {
        lock (_syncRoot)
        {
            PruneExpiredObservations(_timeProvider.UtcNow);
            return _observations
                .Where(item => item.ObservedAtUtc >= sinceUtc)
                .ToArray();
        }
    }

    /// <summary>
    /// 清理超过保留窗口的历史观测数据。
    /// </summary>
    /// <param name="utcNow">当前 UTC 时间。</param>
    private void PruneExpiredObservations(DateTime utcNow)
    {
        int retentionSeconds = _options.RetentionSeconds > 0 ? _options.RetentionSeconds : 900;
        TimeSpan retention = TimeSpan.FromSeconds(retentionSeconds);
        while (_observations.Count > 0 && utcNow - _observations.Peek().ObservedAtUtc > retention)
        {
            _observations.Dequeue();
        }
    }
}
