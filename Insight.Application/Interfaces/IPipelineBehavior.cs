using System.Threading;
using System.Threading.Tasks;

namespace Insight.Application.Interfaces
{
    /// <summary>
    /// 管道行为接口，用于在请求处理管道中插入横切关注点。
    /// </summary>
    /// <typeparam name="TRequest">请求类型</typeparam>
    /// <typeparam name="TResponse">响应类型</typeparam>
    public interface IPipelineBehavior<TRequest, TResponse>
    {
        /// <summary>
        /// 异步处理请求或调用下一个处理程序。
        /// </summary>
        /// <param name="request">请求对象</param>
        /// <param name="next">下一个处理程序的委托</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>表示异步操作的响应结果</returns>
        Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
    }
}
