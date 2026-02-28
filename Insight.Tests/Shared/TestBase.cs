using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Shared
{
    /// <summary>
    /// 所有测试的基类，提供通用的测试设置和工具方法。
    /// </summary>
    public abstract class TestBase
    {
        /// <summary>
        /// 为指定类型创建日志记录器的模拟对象。
        /// </summary>
        /// <typeparam name="T">日志记录器使用的类型</typeparam>
        /// <returns>模拟的日志记录器</returns>
        protected Mock<ILogger<T>> CreateMockLogger<T>()
        {
            return new Mock<ILogger<T>>();
        }

        /// <summary>
        /// 验证两个值相等。
        /// </summary>
        /// <typeparam name="T">值的类型</typeparam>
        /// <param name="expected">期望值</param>
        /// <param name="actual">实际值</param>
        /// <param name="message">自定义错误消息</param>
        protected void AssertEqual<T>(T expected, T actual, string? message = null)
        {
            actual.Should().Be(expected, message);
        }

        /// <summary>
        /// 验证条件为真。
        /// </summary>
        /// <param name="condition">要验证的条件</param>
        /// <param name="message">自定义错误消息</param>
        protected void AssertTrue(bool condition, string? message = null)
        {
            condition.Should().BeTrue(message);
        }

        /// <summary>
        /// 验证条件为假。
        /// </summary>
        /// <param name="condition">要验证的条件</param>
        /// <param name="message">自定义错误消息</param>
        protected void AssertFalse(bool condition, string? message = null)
        {
            condition.Should().BeFalse(message);
        }

        /// <summary>
        /// 验证对象不为空。
        /// </summary>
        /// <typeparam name="T">对象的类型</typeparam>
        /// <param name="obj">对象</param>
        /// <param name="message">自定义错误消息</param>
        protected void AssertNotNull<T>(T obj, string? message = null)
        {
            obj.Should().NotBeNull(message);
        }

        /// <summary>
        /// 验证对象为空。
        /// </summary>
        /// <typeparam name="T">对象的类型</typeparam>
        /// <param name="obj">对象</param>
        /// <param name="message">自定义错误消息</param>
        protected void AssertNull<T>(T obj, string? message = null)
        {
            obj.Should().BeNull(message);
        }

        /// <summary>
        /// 异步延迟。
        /// </summary>
        /// <param name="milliseconds">延迟时间（毫秒），默认 100ms</param>
        /// <returns>表示异步延迟的任务</returns>
        protected async Task DelayAsync(int milliseconds = 100)
        {
            await Task.Delay(milliseconds);
        }
    }
}
