using RabbitMQ.Client;
using System.Reflection;

namespace Insight.Tests.Infrastructure;

public class RabbitMqChannelDispatchProxy : DispatchProxy
{
    public List<(string MethodName, object?[] Arguments)> Invocations { get; } = new();

    public Action<string, object?[]>? OnInvoke { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod == null)
        {
            return null;
        }

        object?[] invocationArguments = args ?? [];
        Invocations.Add((targetMethod.Name, invocationArguments));
        OnInvoke?.Invoke(targetMethod.Name, invocationArguments);
        Type returnType = targetMethod.ReturnType;

        if (targetMethod.Name == "get_IsOpen")
        {
            return true;
        }

        if (returnType == typeof(void))
        {
            return null;
        }

        if (returnType == typeof(ValueTask))
        {
            return default(ValueTask);
        }

        if (returnType == typeof(Task))
        {
            return Task.CompletedTask;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
        {
            Type resultType = returnType.GetGenericArguments()[0];
            object? result = resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
            return Activator.CreateInstance(returnType, result);
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            Type resultType = returnType.GetGenericArguments()[0];
            object? result = resultType.IsValueType ? Activator.CreateInstance(resultType) : null;
            MethodInfo fromResult = typeof(Task).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(x => x.Name == nameof(Task.FromResult) && x.IsGenericMethodDefinition)
                .MakeGenericMethod(resultType);
            return fromResult.Invoke(null, [result]);
        }

        if (returnType.IsValueType)
        {
            return Activator.CreateInstance(returnType);
        }

        return null;
    }
}
