using FluentAssertions;
using Insight.Application.Validation;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;
using NUnit.Framework;
using Insight.Tests.Shared;

namespace Insight.Tests.Validation;

/// <summary>
/// 验证器基类测试。
/// </summary>
[TestFixture]
public class ValidatorBaseTests : TestBase
{
    /// <summary>
    /// 测试单个规则验证成功。
    /// </summary>
    [Test]
    public async Task Should_ValidateSuccessfully_When_AllRulesPass()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(true);

        // Act
        var result = await validator.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// 测试单个规则验证失败。
    /// </summary>
    [Test]
    public async Task Should_ReturnInvalid_When_RuleFails()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(false);

        // Act
        var result = await validator.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
    }

    /// <summary>
    /// 测试多个规则都成功。
    /// </summary>
    [Test]
    public async Task Should_PassAllRules_When_MultipleRulesSucceed()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(true);
        validator.AddTestRule(true);
        validator.AddTestRule(true);

        // Act
        var result = await validator.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// 测试多个规则中一个失败。
    /// </summary>
    [Test]
    public async Task Should_FailWhenOneRuleFails()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(true);
        validator.AddTestRule(false);
        validator.AddTestRule(true);

        // Act
        var result = await validator.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
    }

    /// <summary>
    /// 测试多个规则都失败。
    /// </summary>
    [Test]
    public async Task Should_CollectAllErrors_When_MultipleRulesFail()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(false);
        validator.AddTestRule(false);
        validator.AddTestRule(false);

        // Act
        var result = await validator.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(3);
    }

    /// <summary>
    /// 测试验证空对象抛出异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowArgumentNullException_When_ObjectIsNull()
    {
        // Arrange
        var validator = new TestValidator();

        // Act & Assert
        await validator.Invoking(v => v.ValidateAsync(null!)).Should().ThrowAsync<ArgumentNullException>();
    }

    /// <summary>
    /// 测试使用取消令牌验证。
    /// </summary>
    [Test]
    public async Task Should_ValidateWithCancellationToken()
    {
        // Arrange
        var validator = new TestValidator();
        validator.AddTestRule(true);
        var cancellationToken = new CancellationToken();

        // Act
        var result = await validator.ValidateAsync("test", cancellationToken);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// 用于测试的验证器实现。
    /// </summary>
    private class TestValidator : ValidatorBase<string>
    {
        /// <summary>
        /// 添加测试规则。
        /// </summary>
        public void AddTestRule(bool shouldSucceed)
        {
            AddRule(new TestRule(shouldSucceed));
        }

        /// <summary>
        /// 测试规则。
        /// </summary>
        private class TestRule : BaseValidationRule<string>
        {
            private readonly bool _shouldSucceed;

            public TestRule(bool shouldSucceed)
            {
                _shouldSucceed = shouldSucceed;
            }

            public override string RuleName => "TestRule";

            protected override Task ExecuteAsync(string obj, IValidationResult result, CancellationToken cancellationToken)
            {
                if (!_shouldSucceed)
                {
                    result.AddError(new ValidationError("test", "Test validation failed"));
                }

                return Task.CompletedTask;
            }
        }
    }
}
