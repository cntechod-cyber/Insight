// @file test-register-query-handler.cs
// @description 应用服务注册测试查询处理器。

using Insight.Application.Core.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Tests.Extensions;

/// <summary>
/// 应用服务注册测试查询处理器。
/// </summary>
public class TestRegisterQueryHandler : IQueryHandler<TestRegisterQuery, string>
{
    /// <summary>
    /// 异步处理查询并返回结果。
    /// </summary>
    /// <param name="query">查询对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>查询结果</returns>
    public Task<IResult<string>> HandleAsync(TestRegisterQuery query, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IResult<string>>(Result<string>.Success("value"));
    }
}


