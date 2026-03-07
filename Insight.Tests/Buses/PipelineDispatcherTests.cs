using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Services;
using Insight.Tests.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Insight.Tests.Buses;

[TestFixture]
public class PipelineDispatcherTests
{
    [Test]
    public async Task Should_ExecuteBehaviorsInRegistrationOrder()
    {
        var services = new ServiceCollection();
        var traces = new List<string>();
        services.AddSingleton<IPipelineBehavior<TestRequest, string>>(new TraceBehavior("b1", traces));
        services.AddSingleton<IPipelineBehavior<TestRequest, string>>(new TraceBehavior("b2", traces));
        var provider = services.BuildServiceProvider();
        var dispatcher = new PipelineDispatcher(provider);

        var result = await dispatcher.DispatchAsync<TestRequest, string>(
            new TestRequest(),
            _ =>
            {
                traces.Add("handler");
                return Task.FromResult("ok");
            },
            CancellationToken.None);

        result.Should().Be("ok");
        traces.Should().Equal("b1-before", "b2-before", "handler", "b2-after", "b1-after");
    }

    [Test]
    public async Task Should_ShortCircuit_When_BehaviorDoesNotCallNext()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IPipelineBehavior<TestRequest, string>>(new ShortCircuitBehavior("blocked"));
        var provider = services.BuildServiceProvider();
        var dispatcher = new PipelineDispatcher(provider);
        var handlerCalled = false;

        var result = await dispatcher.DispatchAsync<TestRequest, string>(
            new TestRequest(),
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult("ok");
            },
            CancellationToken.None);

        result.Should().Be("blocked");
        handlerCalled.Should().BeFalse();
    }

    [Test]
    public async Task Should_ThrowException_When_RequestIsNull()
    {
        var provider = new ServiceCollection().BuildServiceProvider();
        var dispatcher = new PipelineDispatcher(provider);

        var action = async () => await dispatcher.DispatchAsync<TestRequest, string>(
            null!,
            _ => Task.FromResult("ok"),
            CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task Should_ThrowException_When_HandlerIsNull()
    {
        var provider = new ServiceCollection().BuildServiceProvider();
        var dispatcher = new PipelineDispatcher(provider);

        var action = async () => await dispatcher.DispatchAsync<TestRequest, string>(
            new TestRequest(),
            null!,
            CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public void Should_ThrowException_When_ServiceProviderIsNull()
    {
        var action = () => new PipelineDispatcher(null!);
        action.Should().Throw<ArgumentNullException>();
    }

    private sealed class TraceBehavior : IPipelineBehavior<TestRequest, string>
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
            var result = await next();
            _traces.Add($"{_name}-after");
            return result;
        }
    }

    private sealed class ShortCircuitBehavior : IPipelineBehavior<TestRequest, string>
    {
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
}
