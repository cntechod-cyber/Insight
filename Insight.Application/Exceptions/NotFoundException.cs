namespace Insight.Application.Exceptions;

/// <summary>
/// 未找到异常，表示请求的资源不存在。
/// </summary>
public class NotFoundException : ApplicationException
{
    /// <summary>
    /// 初始化未找到异常。
    /// </summary>
    /// <param name="resourceName">资源名称</param>
    /// <param name="id">资源标识</param>
    public NotFoundException(string resourceName, object id)
        : base($"找不到 {resourceName}，标识为: {id}", "NOT_FOUND")
    {
    }
}
