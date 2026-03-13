using Insight.Application.Validation.Abstracts;
using Insight.Application.Validation.Interfaces;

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