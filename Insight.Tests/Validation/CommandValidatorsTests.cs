using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Validation;
using Insight.Models.Enums;
using NUnit.Framework;

namespace Insight.Tests.Validation;

/// <summary>
/// 关键命令验证器测试。
/// </summary>
[TestFixture]
public class CommandValidatorsTests
{
    [Test]
    public async Task Should_ReportErrors_When_ActivateLicenseCommandInvalid()
    {
        ActivateLicenseCommandValidator validator = new();

        var result = await validator.ValidateAsync(new ActivateLicenseCommand
        {
            LicenseKey = string.Empty,
            IdempotencyKey = string.Empty,
            CertificatePayload = "payload"
        }, CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.GetErrorMessages().Should().Contain("许可证密钥不能为空。");
        result.GetErrorMessages().Should().Contain("幂等键不能为空。");
        result.GetErrorMessages().Should().Contain("许可证证书载荷与签名必须同时提供。");
    }

    [Test]
    public async Task Should_NotRequireLicenseKey_When_LicenseTokenProvided()
    {
        ActivateLicenseCommandValidator validator = new();

        var result = await validator.ValidateAsync(new ActivateLicenseCommand
        {
            LicenseToken = "token-value",
            IdempotencyKey = "idp-activate-001"
        }, CancellationToken.None);

        result.IsValid.Should().BeTrue();
    }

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

    [Test]
    public async Task Should_ReportErrors_When_ChangeLicenseStatusCommandInvalid()
    {
        ChangeLicenseStatusCommandValidator validator = new();

        var result = await validator.ValidateAsync(new ChangeLicenseStatusCommand
        {
            LicenseKey = string.Empty,
            Operation = LicenseStatusChangeOperation.Renew,
            RenewDays = 0,
            IdempotencyKey = string.Empty
        }, CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.GetErrorMessages().Should().Contain("许可证密钥不能为空。");
        result.GetErrorMessages().Should().Contain("幂等键不能为空。");
        result.GetErrorMessages().Should().Contain("续期天数必须大于零。");
    }
}