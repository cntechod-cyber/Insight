using FluentAssertions;
using Insight.Application.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Services;

[TestFixture]
public class ModulePermissionScannerTests
{
    [Test]
    public void Should_ReturnEmpty_When_AssembliesNull()
    {
        var scanner = new ModulePermissionScanner();

        IReadOnlyCollection<PermissionDefinition> result = scanner.Scan(null!);

        result.Should().BeEmpty();
    }

    [Test]
    public void Should_ReturnEmpty_When_NoProvidersFound()
    {
        var scanner = new ModulePermissionScanner();

        IReadOnlyCollection<PermissionDefinition> result = scanner.Scan(new[] { typeof(string).Assembly });

        result.Should().BeEmpty();
    }

    [Test]
    public void Should_ReturnDistinctAndOrderedPermissions_When_ProvidersOverlap()
    {
        var scanner = new ModulePermissionScanner();

        IReadOnlyCollection<PermissionDefinition> result = scanner.Scan(new[] { typeof(TestPermissionProviderAlpha).Assembly });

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

        IReadOnlyCollection<PermissionDefinition> result = scanner.Scan(new[] { typeof(TestPermissionProviderThrowingCtor).Assembly });

        result.Should().Contain(item => string.Equals(item.Name, "perm.alpha", StringComparison.OrdinalIgnoreCase));
        result.Should().Contain(item => string.Equals(item.Name, "perm.read", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public void Should_LogWarning_When_ProviderConstructionFails()
    {
        var logger = new Mock<ILogger<ModulePermissionScanner>>();
        var scanner = new ModulePermissionScanner(logger.Object);

        IReadOnlyCollection<PermissionDefinition> result = scanner.Scan(new[] { typeof(TestPermissionProviderThrowingCtor).Assembly });

        result.Should().Contain(item => string.Equals(item.Name, "perm.alpha", StringComparison.OrdinalIgnoreCase));
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("failed to create permission provider")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
