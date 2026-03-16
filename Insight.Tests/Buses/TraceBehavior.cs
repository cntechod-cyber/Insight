using Insight.Application.Core.Interfaces;
using Insight.Tests.Behaviors;

namespace Insight.Tests.Buses;

internal sealed class TraceBehavior : IPipelineBehavior<TestRequest, string>
{
    /// <summary>
    /// 行为名称。
    /// </summary>
    private readonly string _name;

    /// <summary>
    /// 执行轨迹集合。
    /// </summary>
    private readonly IList<string> _traces;

    public TraceBehavior(string name, IList<string> traces)
    {
        _name = name;
        _traces = traces;
    }

    public async Task<string> Handle(TestRequest request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
    {
        _traces.Add($"{_name}-before");
        string result = await next();
        _traces.Add($"{_name}-after");
        return result;
    }
}


