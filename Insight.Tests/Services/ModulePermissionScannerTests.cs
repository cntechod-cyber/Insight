using FluentAssertions;
using Insight.Application.Core.Services;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class ModulePermissionScannerTests
{
    [Test]
    public void Should_ReturnEmpty_When_AssembliesNull()
    {
        var scanner = new ModulePermissionScanner();

        var result = scanner.Scan(null!);

        result.Should().BeEmpty();
    }

    [Test]
    public void Should_ReturnEmpty_When_NoProvidersFound()
    {
        var scanner = new ModulePermissionScanner();

        var result = scanner.Scan(new[] { typeof(string).Assembly });

        result.Should().BeEmpty();
    }

    [Test]
    public void Should_ReturnDistinctAndOrderedPermissions_When_ProvidersOverlap()
    {
        var scanner = new ModulePermissionScanner();

        var result = scanner.Scan(new[] { typeof(TestPermissionProviderAlpha).Assembly });

        result.Should().NotBeEmpty();
        result.Select(item => item.Name).Should().BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
        result.Count(item => string.Equals(item.Name, "perm.read", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        result.Should().Contain(item => string.Equals(item.Name, "perm.alpha", StringComparison.OrdinalIgnoreCase));
        result.Should().Contain(item => string.Equals(item.Name, "perm.zeta", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public void Should_IgnoreProvidersWithFailingConstructor()
    {
        var scanner = new ModulePermissionScanner();

        var result = scanner.Scan(new[] { typeof(TestPermissionProviderThrowingCtor).Assembly });

        result.Should().Contain(item => string.Equals(item.Name, "perm.alpha", StringComparison.OrdinalIgnoreCase));
        result.Should().Contain(item => string.Equals(item.Name, "perm.read", StringComparison.OrdinalIgnoreCase));
    }
}


