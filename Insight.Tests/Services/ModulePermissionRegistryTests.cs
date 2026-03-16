using FluentAssertions;
using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Application.Core.Services;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class ModulePermissionRegistryTests
{
    [Test]
    public void Should_ReturnScannerResults_When_GetAllCalled()
    {
        var expected = new[]
        {
            new PermissionDefinition("perm.read", "read", "ModuleA")
        };
        var scanner = new SpyModulePermissionScanner { Result = expected };
        var registry = new ModulePermissionRegistry(scanner);

        var result = registry.GetAll();

        result.Should().BeEquivalentTo(expected);
        scanner.LastAssemblies.Should().NotBeNull();
        scanner.LastAssemblies!.All(assembly => !assembly.IsDynamic).Should().BeTrue();
    }
}


