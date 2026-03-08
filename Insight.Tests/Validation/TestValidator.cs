using Insight.Application.Validation.Abstracts;

namespace Insight.Tests.Validation;

internal class TestValidator : ValidatorBase<string>
{
    public void AddTestRule(bool shouldSucceed)
    {
        AddRule(new TestRule(shouldSucceed));
    }
}
