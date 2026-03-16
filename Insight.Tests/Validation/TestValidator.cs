using Insight.Application.Core.Validation.Abstracts;

namespace Insight.Tests.Validation;

internal class TestValidator : ValidatorBase<string>
{
    public void AddTestRule(bool shouldSucceed)
    {
        AddRule(new TestRule(shouldSucceed));
    }
}


