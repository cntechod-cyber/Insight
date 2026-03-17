using FluentAssertions;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 获取系统安全检测事件查询处理器测试。
/// </summary>
[TestFixture]
public class GetSystemSecurityDetectionsQueryHandlerTests
{
    /// <summary>
    /// 测试查询处理器会返回最近的检测事件。
    /// </summary>
    [Test]
    public async Task Should_ReturnRecentDetections_When_QueryHandled()
    {
        InMemorySystemSecurityDetectionStore store = new();
        store.Record(new SystemSecurityDetectionEntry("system-integrity", "protected_file_changed", "file changed", "appsettings.json", false, null, DateTime.UtcNow));
        GetSystemSecurityDetectionsQueryHandler handler = new(store);

        var result = await handler.HandleAsync(new GetSystemSecurityDetectionsQuery { Page = 1, PageSize = 10 }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle();
        result.Value.Items.Single().Detector.Should().Be("system-integrity");
    }
}
