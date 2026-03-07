using Insight.Application.Interfaces;
using Insight.Tests.Behaviors;

namespace Insight.Tests.Buses;

internal sealed class TraceBehavior : IPipelineBehavior<TestRequest, string>
{
    private readonly string _name;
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
