using FluentAssertions;
using Insight.Application.Validation;
using Insight.Application.Validation.Interfaces;
using Insight.Application.Validation.Models;
using Insight.Tests.Shared;
using NUnit.Framework;

namespace Insight.Tests.Validation;

/// <summary>
/// 验证规则基类测试。
/// </summary>
[TestFixture]
public class ValidationRuleTests : TestBase
{
    /// <summary>
    /// 测试规则验证成功。
    /// </summary>
    [Test]
    public async Task Should_ReturnValidResult_When_RuleSucceeds()
    {
        // Arrange
        var rule = new TestValidationRule(true);

        // Act
        var result = await rule.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// 测试规则验证失败。
    /// </summary>
    [Test]
    public async Task Should_ReturnInvalidResult_When_RuleFails()
    {
        // Arrange
        var rule = new TestValidationRule(false);

        // Act
        var result = await rule.ValidateAsync("test");

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Message.Should().Be("Test validation failed");
    }

    /// <summary>
    /// 测试规则带取消令牌。
    /// </summary>
    [Test]
    public async Task Should_ValidateWithCancellationToken()
    {
        // Arrange
        var rule = new TestValidationRule(true);
        var cancellationToken = new CancellationToken();

        // Act
        var result = await rule.ValidateAsync("test", cancellationToken);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// 测试验证规则名称。
    /// </summary>
    [Test]
    public void Should_HaveRuleName()
    {
        // Arrange
        var rule = new TestValidationRule(true);

        // Act & Assert
        rule.RuleName.Should().Be("TestRule");
    }

    /// <summary>
    /// 用于测试的验证规则实现。
    /// </summary>
    private class TestValidationRule : BaseValidationRule<string>
    {
        private readonly bool _shouldSucceed;

        public TestValidationRule(bool shouldSucceed)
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
