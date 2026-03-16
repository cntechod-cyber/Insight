// @file test-register-void-command-handler.cs
// @description 应用服务注册测试无返回值命令处理器。

using Insight.Application.Core.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;

namespace Insight.Tests.Extensions;

/// <summary>
/// 应用服务注册测试无返回值命令处理器。
/// </summary>
public class TestRegisterVoidCommandHandler : ICommandHandlerVoid<TestRegisterVoidCommand>
{
    /// <summary>
    /// 异步处理命令并返回结果。
    /// </summary>
    /// <param name="command">命令对象</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>处理结果</returns>
    public Task<IResult> HandleAsync(TestRegisterVoidCommand command, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IResult>(new SuccessResult());
    }
}


