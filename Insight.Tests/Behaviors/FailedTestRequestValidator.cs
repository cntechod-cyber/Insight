using Insight.Application.Validation;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;

namespace Insight.Tests.Behaviors;

internal sealed class FailedTestRequestValidator : IValidator<TestRequest>
{
    public Task<IValidationResult> ValidateAsync(TestRequest obj, CancellationToken cancellationToken = default)
    {
        ValidationResult result = new();
        result.AddError(new ValidationError("name", "name invalid"));
        return Task.FromResult<IValidationResult>(result);
    }
}
