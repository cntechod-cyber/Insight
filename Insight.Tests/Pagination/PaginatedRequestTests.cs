using FluentAssertions;
using Insight.Shared.Pagination.Models;
using NUnit.Framework;

namespace Insight.Tests.Pagination;

/// <summary>
/// PaginatedRequest 分页请求测试，验证参数校验逻辑。
/// </summary>
public class PaginatedRequestTests
{
    /// <summary>
    /// 测试页索引小于 0 时返回无效结果。
    /// </summary>
    [Test]
    public void Validate_ShouldFailWhenPageIndexNegative()
    {
        var request = new PaginatedRequest { PageIndex = -1, PageSize = 10 };

        (bool isValid, string? errorMessage) = request.Validate();

        isValid.Should().BeFalse();
        errorMessage.Should().Be("页索引不能小于 0");
    }

    /// <summary>
    /// 测试页大小小于等于 0 时返回无效结果。
    /// </summary>
    [Test]
    public void Validate_ShouldFailWhenPageSizeNotPositive()
    {
        var request = new PaginatedRequest { PageIndex = 0, PageSize = 0 };

        (bool isValid, string? errorMessage) = request.Validate();

        isValid.Should().BeFalse();
        errorMessage.Should().Be("每页大小必须大于 0");
    }

    /// <summary>
    /// 测试页大小超过上限时返回无效结果。
    /// </summary>
    [Test]
    public void Validate_ShouldFailWhenPageSizeTooLarge()
    {
        var request = new PaginatedRequest { PageIndex = 0, PageSize = 101 };

        (bool isValid, string? errorMessage) = request.Validate();

        isValid.Should().BeFalse();
        errorMessage.Should().Be("每页大小不能超过 100");
    }

    /// <summary>
    /// 测试合法参数时返回有效结果。
    /// </summary>
    [Test]
    public void Validate_ShouldPassWhenParametersValid()
    {
        var request = new PaginatedRequest { PageIndex = 1, PageSize = 20 };

        (bool isValid, string? errorMessage) = request.Validate();

        isValid.Should().BeTrue();
        errorMessage.Should().BeNull();
    }
}
