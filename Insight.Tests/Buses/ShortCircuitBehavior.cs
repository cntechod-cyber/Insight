using Insight.Application.Core.Interfaces;
using Insight.Tests.Behaviors;

namespace Insight.Tests.Buses;

internal sealed class ShortCircuitBehavior : IPipelineBehavior<TestRequest, string>
{
    /// <summary>
    /// 短路返回值。
    /// </summary>
    private readonly string _value;

    public ShortCircuitBehavior(string value)
    {
        _value = value;
    }

    public Task<string> Handle(TestRequest request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
    {
        return Task.FromResult(_value);
    }
}


