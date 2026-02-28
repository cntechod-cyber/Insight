using FluentAssertions;
using Insight.Application.Validation;
using Insight.Application.Validation.Models;
using NUnit.Framework;
using Insight.Tests.Shared;

namespace Insight.Tests.Validation;

/// <summary>
/// 验证结果测试。
/// </summary>
[TestFixture]
public class ValidationResultTests : TestBase
{
    /// <summary>
    /// 测试新建验证结果无错误。
    /// </summary>
    [Test]
    public void Should_BeValid_When_NoErrorsAdded()
    {
        // Arrange & Act
        var result = new ValidationResult();

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// 测试添加验证错误。
    /// </summary>
    [Test]
    public void Should_BeInvalid_When_ErrorAdded()
    {
        // Arrange
        var result = new ValidationResult();
        var error = new ValidationError("Name", "Name is required");

        // Act
        result.AddError(error);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].PropertyName.Should().Be("Name");
        result.Errors[0].Message.Should().Be("Name is required");
    }

    /// <summary>
    /// 测试添加多个验证错误。
    /// </summary>
    [Test]
    public void Should_ContainMultipleErrors_When_MultipleErrorsAdded()
    {
        // Arrange
        var result = new ValidationResult();
        var error1 = new ValidationError("Name", "Name is required");
        var error2 = new ValidationError("Email", "Email is invalid");

        // Act
        result.AddError(error1);
        result.AddError(error2);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(2);
    }

    /// <summary>
    /// 测试获取错误消息。
    /// </summary>
    [Test]
    public void Should_ReturnErrorMessages_When_ErrorsExist()
    {
        // Arrange
        var result = new ValidationResult();
        result.AddError(new ValidationError("Name", "Name is required"));
        result.AddError(new ValidationError("Email", "Email is invalid"));

        // Act
        var messages = result.GetErrorMessages();

        // Assert
        messages.Should().HaveCount(2);
        messages.Should().Contain("Name is required");
        messages.Should().Contain("Email is invalid");
    }

    /// <summary>
    /// 测试添加空错误应抛出异常。
    /// </summary>
    [Test]
    public void Should_ThrowArgumentNullException_When_ErrorIsNull()
    {
        // Arrange
        var result = new ValidationResult();

        // Act & Assert
        result.Invoking(r => r.AddError(null!)).Should().Throw<ArgumentNullException>();
    }

    /// <summary>
    /// 测试没有错误时获取空消息列表。
    /// </summary>
    [Test]
    public void Should_ReturnEmptyList_When_NoErrors()
    {
        // Arrange
        var result = new ValidationResult();

        // Act
        var messages = result.GetErrorMessages();

        // Assert
        messages.Should().BeEmpty();
    }

    /// <summary>
    /// 测试错误列表是只读的。
    /// </summary>
    [Test]
    public void Should_HaveReadOnlyErrors_List()
    {
        // Arrange
        var result = new ValidationResult();
        result.AddError(new ValidationError("Name", "Required"));

        // Act & Assert
        result.Errors.Should().BeAssignableTo<IReadOnlyList<ValidationError>>();
    }
}
