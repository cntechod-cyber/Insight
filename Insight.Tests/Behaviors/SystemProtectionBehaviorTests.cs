using FluentAssertions;
using Insight.Application.Core.Behaviors;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.SystemManagement.Commands;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Models.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 系统保护行为测试。
/// </summary>
[TestFixture]
public class SystemProtectionBehaviorTests
{
    /// <summary>
    /// 测试系统保护行为会调用执行器并继续执行后续处理。
    /// </summary>
    [Test]
    public async Task Should_InvokeExecutorAndContinue_When_ProtectionStateExists()
    {
        var logger = new Mock<ILogger<SystemProtectionBehavior<RecoverSystemCommand, string>>>();
        var stateStore = new Mock<ISystemProtectionStateStore>();
        var modeExecutor = new Mock<ISystemProtectionModeExecutor>();
        SystemProtectionExecutionContext? capturedContext = null;
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.ReadOnlyDegraded,
                "watchdog heartbeat missing",
                DateTime.UtcNow));
        modeExecutor.Setup(x => x.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .Callback<SystemProtectionExecutionContext, CancellationToken>((context, _) => capturedContext = context)
            .ReturnsAsync(SystemProtectionExecutionDecision.Allow());

        var behavior = new SystemProtectionBehavior<RecoverSystemCommand, string>(logger.Object, stateStore.Object, modeExecutor.Object);
        var request = new RecoverSystemCommand
        {
            AdminKey = "admin-key",
            RecoveryToken = "INSIGHT-RECOVER-KEY",
            IdempotencyKey = "idempotency-key"
        };
        RequestHandlerDelegate<string> next = () => Task.FromResult("ok");

        string result = await behavior.Handle(request, next, CancellationToken.None);

        result.Should().Be("ok");
        capturedContext.Should().NotBeNull();
        capturedContext!.OperationKind.Should().Be(SystemProtectionOperationKind.Recovery);
        capturedContext.RequestId.Should().Be(request.RequestId);
        capturedContext.Snapshot.Mode.Should().Be(SystemProtectionMode.ReadOnlyDegraded);
        modeExecutor.Verify(x => x.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试系统保护行为在执行器给出阻断决策时仍暂不拦截。
    /// </summary>
    [Test]
    public async Task Should_NotIntercept_When_ExecutorReturnsBlockDecision()
    {
        var logger = new Mock<ILogger<SystemProtectionBehavior<RecoverSystemCommand, string>>>();
        var stateStore = new Mock<ISystemProtectionStateStore>();
        var modeExecutor = new Mock<ISystemProtectionModeExecutor>();
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.EmergencyLocked,
                "manual lock",
                DateTime.UtcNow));
        modeExecutor.Setup(x => x.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SystemProtectionExecutionDecision.Block("blocked", "SYSTEM_PROTECTION_BLOCKED"));

        var behavior = new SystemProtectionBehavior<RecoverSystemCommand, string>(logger.Object, stateStore.Object, modeExecutor.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("still-ok");

        string result = await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);

        result.Should().Be("still-ok");
    }

    [Test]
    public async Task Should_ClassifyLoginRequestAsAuthentication()
    {
        var logger = new Mock<ILogger<SystemProtectionBehavior<LoginUserCommand, string>>>();
        var stateStore = new Mock<ISystemProtectionStateStore>();
        var modeExecutor = new Mock<ISystemProtectionModeExecutor>();
        SystemProtectionExecutionContext? capturedContext = null;
        stateStore.Setup(x => x.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.Recovery,
                "manual recovery",
                DateTime.UtcNow));
        modeExecutor.Setup(x => x.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .Callback<SystemProtectionExecutionContext, CancellationToken>((context, _) => capturedContext = context)
            .ReturnsAsync(SystemProtectionExecutionDecision.Allow());

        var behavior = new SystemProtectionBehavior<LoginUserCommand, string>(logger.Object, stateStore.Object, modeExecutor.Object);

        string result = await behavior.Handle(new LoginUserCommand(), () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        capturedContext.Should().NotBeNull();
        capturedContext!.OperationKind.Should().Be(SystemProtectionOperationKind.Authentication);
    }
}
