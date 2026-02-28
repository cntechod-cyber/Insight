using FluentAssertions;
using Insight.Shared.Results.Abstracts;
using Insight.Shared.Results.Models;
using NUnit.Framework;

namespace Insight.Tests.Results
{
    /// <summary>
    /// Result<T> 结果对象单元测试。
    /// </summary>
    public class ResultTests : Shared.TestBase
    {
        /// <summary>
        /// 测试成功结果的创建和属性。
        /// </summary>
        [Test]
        public void Success_WithValidValue_ShouldSetProperties()
        {
            // Arrange
            const int value = 42;

            // Act
            var result = Result<int>.Success(value);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(value);
            result.ErrorMessage.Should().BeNull();
            result.ErrorCode.Should().BeNull();
        }

        /// <summary>
        /// 测试失败结果的创建和属性。
        /// </summary>
        [Test]
        public void Fail_WithMessageAndCode_ShouldSetProperties()
        {
            // Arrange
            const string message = "操作失败";
            const string code = "OPERATION_FAILED";

            // Act
            var result = Result<int>.Fail(message, code);

            // Assert
            result.IsSuccess.Should().BeFalse();
            result.Value.Should().Be(0);
            result.ErrorMessage.Should().Be(message);
            result.ErrorCode.Should().Be(code);
        }

        /// <summary>
        /// 测试失败结果使用默认错误代码。
        /// </summary>
        [Test]
        public void Fail_WithoutErrorCode_ShouldUseDefaultCode()
        {
            // Arrange
            const string message = "操作失败";

            // Act
            var result = Result<int>.Fail(message);

            // Assert
            result.IsSuccess.Should().BeFalse();
            result.ErrorCode.Should().BeNull();
        }

        /// <summary>
        /// 测试成功结果的隐式转换为值。
        /// </summary>
        [Test]
        public void ImplicitOperator_WithSuccessResult_ShouldConvertToValue()
        {
            // Arrange
            const int value = 42;
            var result = Result<int>.Success(value);

            // Act
            int implicitValue = result;

            // Assert
            implicitValue.Should().Be(value);
        }

        /// <summary>
        /// 测试带空值的成功结果。
        /// </summary>
        [Test]
        public void Success_WithNullValue_ShouldBeSuccess()
        {
            // Arrange & Act
            var result = Result<string?>.Success(null);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().BeNull();
        }

        /// <summary>
        /// 测试不同类型的结果。
        /// </summary>
        [Test]
        public void Result_WithDifferentTypes_ShouldWorkCorrectly()
        {
            // Arrange
            const string stringValue = "test";
            var stringResult = Result<string>.Success(stringValue);

            var boolResult = Result<bool>.Success(true);

            var objectResult = Result<object>.Success(new { name = "test" });

            // Act & Assert
            stringResult.IsSuccess.Should().BeTrue();
            stringResult.Value.Should().Be(stringValue);

            boolResult.IsSuccess.Should().BeTrue();
            boolResult.Value.Should().BeTrue();

            objectResult.IsSuccess.Should().BeTrue();
            objectResult.Value.Should().NotBeNull();
        }

        /// <summary>
        /// 测试 SuccessResult 工厂方法。
        /// </summary>
        [Test]
        public void SuccessResult_ShouldCreateSuccessfulResult()
        {
            // Arrange & Act
            var result = new SuccessResult();

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.ErrorMessage.Should().BeNull();
        }

        /// <summary>
        /// 测试 FailureResult 工厂方法。
        /// </summary>
        [Test]
        public void FailureResult_ShouldCreateFailedResult()
        {
            // Arrange
            const string message = "操作失败";
            const string code = "FAILED";

            // Act
            var result = new FailureResult(message, code);

            // Assert
            result.IsSuccess.Should().BeFalse();
            result.ErrorMessage.Should().Be(message);
            result.ErrorCode.Should().Be(code);
        }
    }
}
