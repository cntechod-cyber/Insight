using System.Threading.Tasks;

namespace Insight.Application.Interfaces
{
    /// <summary>
    /// 请求处理委托，用于在管道行为链中调用下一个处理程序。
    /// </summary>
    /// <typeparam name="TResponse">响应类型</typeparam>
    /// <returns>表示异步操作的响应结果</returns>
    public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();
}
