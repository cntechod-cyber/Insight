// @file error-view-model-tests.cs
// @description 错误视图模型单元测试。

using FluentAssertions;
using Insight.Web.Modules.Auth.Requests;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 错误视图模型测试。
/// </summary>
[TestFixture]
public class ErrorViewModelTests
{
    /// <summary>
    /// 测试显示请求标识逻辑。
    /// </summary>
    [Test]
    public void Should_ShowRequestId_When_RequestIdProvided()
    {
        var model = new ErrorViewModel { RequestId = "id" };

        model.ShowRequestId.Should().BeTrue();
    }

    /// <summary>
    /// 测试未设置请求标识时的逻辑。
    /// </summary>
    [Test]
    public void Should_NotShowRequestId_When_RequestIdMissing()
    {
        var model = new ErrorViewModel { RequestId = null };

        model.ShowRequestId.Should().BeFalse();
    }
}


