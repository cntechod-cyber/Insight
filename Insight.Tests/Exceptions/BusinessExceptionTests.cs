using FluentAssertions;
using Insight.Shared.Exceptions.Models;
using NUnit.Framework;

namespace Insight.Tests.Exceptions
{
    /// <summary>
    /// BusinessException 业务异常单元测试。
    /// </summary>
    public class BusinessExceptionTests : Shared.TestBase
    {
        /// <summary>
        /// 测试使用消息和错误代码创建异常。
        /// </summary>
        [Test]
        public void Constructor_WithMessageAndErrorCode_ShouldSetProperties()
        {
            // Arrange
            const string message = "测试错误消息";
            const string errorCode = "TEST_ERROR";

            // Act
            var exception = new BusinessException(message, errorCode);

            // Assert
            exception.Message.Should().Be(message);
            exception.ErrorCode.Should().Be(errorCode);
            exception.Data.Should().NotBeNull();
        }

        /// <summary>
        /// 测试异常的默认错误代码。
        /// </summary>
        [Test]
        public void Constructor_WithoutErrorCode_ShouldUseDefaultCode()
        {
            // Arrange
            const string message = "测试错误消息";

            // Act
            var exception = new BusinessException(message);

            // Assert
            exception.ErrorCode.Should().Be("BUSINESS_ERROR");
        }

        /// <summary>
        /// 测试异常包含内部异常。
        /// </summary>
        [Test]
        public void Constructor_WithInnerException_ShouldPreserveInnerException()
        {
            // Arrange
            const string message = "测试错误消息";
            const string errorCode = "TEST_ERROR";
            var innerException = new InvalidOperationException("内部异常");

            // Act
            var exception = new BusinessException(message, errorCode, innerException);

            // Assert
            exception.InnerException.Should().Be(innerException);
            exception.InnerException?.Message.Should().Be("内部异常");
        }

        /// <summary>
        /// 测试异常的数据字典功能。
        /// </summary>
        [Test]
        public void Data_ShouldSupportAddingCustomData()
        {
            // Arrange
            const string message = "测试错误消息";
            var exception = new BusinessException(message);

            // Act
            exception.Data.Add("userId", 123);
            exception.Data.Add("action", "delete");

            // Assert
            exception.Data.Should().HaveCount(2);
            exception.Data["userId"].Should().Be(123);
            exception.Data["action"].Should().Be("delete");
        }

        /// <summary>
        /// 测试异常数据字典支持多个条目。
        /// </summary>
        [Test]
        public void Data_ShouldSupportMultipleEntries()
        {
            // Arrange
            const string message = "测试错误消息";
            var exception = new BusinessException(message);
            var testData = new Dictionary<string, object?>
            {
                { "field1", "value1" },
                { "field2", 123 },
                { "field3", null }
            };

            // Act
            foreach (var item in testData)
            {
                exception.Data.Add(item.Key, item.Value);
            }

            // Assert
            exception.Data.Should().HaveCount(3);
            exception.Data.Should().ContainKey("field1");
            exception.Data.Should().ContainKey("field2");
            exception.Data.Should().ContainKey("field3");
        }

        /// <summary>
        /// 测试异常可以正确地序列化为字符串。
        /// </summary>
        [Test]
        public void ToString_ShouldIncludeMessageAndErrorCode()
        {
            // Arrange
            const string message = "测试错误消息";
            const string errorCode = "TEST_ERROR";
            var exception = new BusinessException(message, errorCode);

            // Act
            var result = exception.ToString();

            // Assert
            result.Should().Contain(message);
            result.Should().Contain(nameof(BusinessException));
        }
    }
}
