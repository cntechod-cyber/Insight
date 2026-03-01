using System;
using System.Threading;
using System.Threading.Tasks;

namespace Insight.Shared.UnitOfWork
{
    /// <summary>
    /// 异步执行器接口，用于执行可重试的数据库操作。
    /// </summary>
    public interface IAsyncExecutor
    {
        /// <summary>
        /// 异步执行指定的操作。
        /// </summary>
        /// <typeparam name="TResult">操作结果类型</typeparam>
        /// <param name="operation">要执行的操作</param>
        /// <returns>表示异步操作的结果</returns>
        Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> operation);
    }
}
