using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Models.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 基于规则表的系统保护模式执行器测试。
/// </summary>
[TestFixture]
public class RulesBasedSystemProtectionModeExecutorTests
{
    /// <summary>
    /// 测试只读降级模式下会阻断写操作。
    /// </summary>
    [Test]
    public async Task Should_BlockWrite_When_ModeIsReadOnlyDegraded()
    {
        Mock<ILogger<RulesBasedSystemProtectionModeExecutor>> logger = new();
        RulesBasedSystemProtectionModeExecutor executor = new(logger.Object);
        SystemProtectionExecutionContext context = new(
            "CreateUserCommand",
            "req-1",
            SystemProtectionOperationKind.Write,
            new SystemProtectionStateSnapshot(SystemProtectionMode.ReadOnlyDegraded, "rate-limit", DateTime.UtcNow));

        SystemProtectionExecutionDecision decision = await executor.EvaluateAsync(context, CancellationToken.None);

        decision.ShouldBlock.Should().BeTrue();
        decision.ErrorCode.Should().Be("SYSTEM_PROTECTION_READONLYDEGRADED");
    }

    /// <summary>
    /// 测试恢复模式下允许认证操作。
    /// </summary>
    [Test]
    public async Task Should_AllowAuthentication_When_ModeIsRecovery()
    {
        Mock<ILogger<RulesBasedSystemProtectionModeExecutor>> logger = new();
        RulesBasedSystemProtectionModeExecutor executor = new(logger.Object);
        SystemProtectionExecutionContext context = new(
            "LoginUserCommand",
            "req-2",
            SystemProtectionOperationKind.Authentication,
            new SystemProtectionStateSnapshot(SystemProtectionMode.Recovery, "manual", DateTime.UtcNow));

        SystemProtectionExecutionDecision decision = await executor.EvaluateAsync(context, CancellationToken.None);

        decision.ShouldBlock.Should().BeFalse();
    }

    /// <summary>
    /// 测试紧急锁定模式下会阻断认证操作。
    /// </summary>
    [Test]
    public async Task Should_BlockAuthentication_When_ModeIsEmergencyLocked()
    {
        Mock<ILogger<RulesBasedSystemProtectionModeExecutor>> logger = new();
        RulesBasedSystemProtectionModeExecutor executor = new(logger.Object);
        SystemProtectionExecutionContext context = new(
            "LoginUserCommand",
            "req-3",
            SystemProtectionOperationKind.Authentication,
            new SystemProtectionStateSnapshot(SystemProtectionMode.EmergencyLocked, "manual", DateTime.UtcNow));

        SystemProtectionExecutionDecision decision = await executor.EvaluateAsync(context, CancellationToken.None);

        decision.ShouldBlock.Should().BeTrue();
        decision.Reason.Should().Contain("紧急锁定模式");
    }
}
