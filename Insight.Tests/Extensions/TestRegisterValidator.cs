using Insight.Application.Core.Validation.Abstracts;
using Insight.Application.Core.Validation.Interfaces;

namespace Insight.Tests.Extensions;

/// <summary>
/// 应用服务注册测试验证器。
/// </summary>
public sealed class TestRegisterValidator : ValidatorBase<TestRegisterCommand>, IValidator<TestRegisterCommand>
{
    /// <summary>
    /// 配置测试规则。
    /// </summary>
    public TestRegisterValidator()
    {
    }
}

