using Insight.Application.Validation;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;

namespace Insight.Tests.Validation;

internal class TestValidationRule : BaseValidationRule<string>
{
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
