using Insight.Application.Core.Validation.Abstracts;
using Insight.Application.Core.Validation.Interfaces;
using Insight.Application.Core.Validation.Models;

namespace Insight.Tests.Validation;

internal class TestValidationRule : BaseValidationRule<string>
{
    /// <summary>
    /// 是否返回成功结果。
    /// </summary>
    private readonly bool _shouldSucceed;

    public TestValidationRule(bool shouldSucceed)
    {
        _shouldSucceed = shouldSucceed;
    }

    public override string RuleName => "TestRule";

    protected override Task ExecuteAsync(string obj, IValidationResult result, CancellationToken cancellationToken)
    {
        if (!_shouldSucceed)
        {
            result.AddError(new ValidationError("test", "Test validation failed"));
        }

        return Task.CompletedTask;
    }
}


