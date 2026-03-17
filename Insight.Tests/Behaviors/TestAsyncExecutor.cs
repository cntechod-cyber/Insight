// @file test-async-executor.cs
// @description 测试用异步执行器实现。

using Insight.Shared.UnitOfWork.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 测试用异步执行器实现。
/// </summary>
public class TestAsyncExecutor : IAsyncExecutor
{
    /// <summary>
    /// 异步执行指定的操作。
    /// </summary>
    /// <typeparam name="TResult">操作结果类型</typeparam>
    /// <param name="operation">要执行的操作</param>
    /// <returns>表示异步操作的结果</returns>
    public Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> operation)
    {
        return operation();
    }
}
