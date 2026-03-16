using FluentAssertions;
using Insight.Application.Core.Messaging.Commands;
using Insight.Application.Core.Validation;
using NUnit.Framework;

namespace Insight.Tests.Validation;

/// <summary>
/// 关键命令验证器测试。
/// </summary>
[TestFixture]
public class CommandValidatorsTests
{
    [Test]
    public async Task Should_ReportErrors_When_RecoverSystemCommandInvalid()
    {
        RecoverSystemCommandValidator validator = new();

        var result = await validator.ValidateAsync(new RecoverSystemCommand
        {
            AdminKey = string.Empty,
            RecoveryToken = "bad token",
            IdempotencyKey = string.Empty
        }, CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.GetErrorMessages().Should().Contain("管理员密钥不能为空。");
        result.GetErrorMessages().Should().Contain("恢复令牌格式无效。");
        result.GetErrorMessages().Should().Contain("幂等键不能为空。");
    }
}


