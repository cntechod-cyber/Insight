using FluentAssertions;
using Insight.Application.Core.Services;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class ModulePermissionCatalogTests
{
    [Test]
    public void Should_ReturnEmptyDefinitions_When_Created()
    {
        var catalog = new ModulePermissionCatalog();

        catalog.Definitions.Should().NotBeNull();
        catalog.Definitions.Should().BeEmpty();
    }
}


