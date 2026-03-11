using FluentAssertions;
using Insight.Web.Services.Filters;
using Microsoft.OpenApi;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class SwaggerHeaderOperationFilterTests
{
    [Test]
    public void Should_AddExpectedHeaders_When_OperationHasNoCustomHeaders()
    {
        var filter = new SwaggerHeaderOperationFilter();
        var operation = new OpenApiOperation
        {
            Parameters = new List<IOpenApiParameter>()
        };

        filter.Apply(operation, null!);

        operation.Parameters.Should().Contain(x => x.Name == "X-User-Id" && x.In == ParameterLocation.Header);
        operation.Parameters.Should().Contain(x => x.Name == "X-User-Roles" && x.In == ParameterLocation.Header);
    }

    [Test]
    public void Should_NotDuplicateHeaders_When_OperationAlreadyContainsHeaders()
    {
        var filter = new SwaggerHeaderOperationFilter();
        var operation = new OpenApiOperation
        {
            Parameters = new List<IOpenApiParameter>
            {
                new OpenApiParameter { Name = "X-User-Id", In = ParameterLocation.Header },
                new OpenApiParameter { Name = "X-User-Roles", In = ParameterLocation.Header }
            }
        };

        filter.Apply(operation, null!);

        operation.Parameters.Count(x => x.Name == "X-User-Id").Should().Be(1);
        operation.Parameters.Count(x => x.Name == "X-User-Roles").Should().Be(1);
    }
}
