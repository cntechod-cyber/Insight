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
        Mock<ILogger<SystemProtectionBehavior<RecoverSystemCommand, string>>> logger = new();
        Mock<ISystemProtectionStateStore> stateStore = new();
        Mock<ISystemProtectionModeExecutor> modeExecutor = new();
        SystemProtectionExecutionContext? capturedContext = null;
        stateStore.Setup(item => item.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.ReadOnlyDegraded,
                "watchdog heartbeat missing",
                DateTime.UtcNow));
        modeExecutor.Setup(item => item.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .Callback<SystemProtectionExecutionContext, CancellationToken>((context, _) => capturedContext = context)
            .ReturnsAsync(SystemProtectionExecutionDecision.Allow());

        SystemProtectionBehavior<RecoverSystemCommand, string> behavior = new(logger.Object, stateStore.Object, modeExecutor.Object);
        RecoverSystemCommand request = new()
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
        modeExecutor.Verify(item => item.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// 测试系统保护行为在执行器给出阻断决策时会抛出业务异常。
    /// </summary>
    [Test]
    public async Task Should_ThrowApplicationException_When_ExecutorReturnsBlockDecision()
    {
        Mock<ILogger<SystemProtectionBehavior<RecoverSystemCommand, string>>> logger = new();
        Mock<ISystemProtectionStateStore> stateStore = new();
        Mock<ISystemProtectionModeExecutor> modeExecutor = new();
        stateStore.Setup(item => item.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.EmergencyLocked,
                "manual lock",
                DateTime.UtcNow));
        modeExecutor.Setup(item => item.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SystemProtectionExecutionDecision.Block("blocked", "SYSTEM_EMERGENCY_LOCKED"));

        SystemProtectionBehavior<RecoverSystemCommand, string> behavior = new(logger.Object, stateStore.Object, modeExecutor.Object);
        RequestHandlerDelegate<string> next = () => Task.FromResult("still-ok");

        Func<Task> action = async () => _ = await behavior.Handle(new RecoverSystemCommand(), next, CancellationToken.None);

        global::Insight.Application.Core.Exceptions.ApplicationException exception =
            (await action.Should().ThrowAsync<global::Insight.Application.Core.Exceptions.ApplicationException>()).Which;
        exception.ErrorCode.Should().Be("SYSTEM_EMERGENCY_LOCKED");
    }

    /// <summary>
    /// 测试登录请求会被识别为认证操作。
    /// </summary>
    [Test]
    public async Task Should_ClassifyLoginRequestAsAuthentication()
    {
        Mock<ILogger<SystemProtectionBehavior<LoginUserCommand, string>>> logger = new();
        Mock<ISystemProtectionStateStore> stateStore = new();
        Mock<ISystemProtectionModeExecutor> modeExecutor = new();
        SystemProtectionExecutionContext? capturedContext = null;
        stateStore.Setup(item => item.GetCurrent())
            .Returns(new SystemProtectionStateSnapshot(
                SystemProtectionMode.Recovery,
                "manual recovery",
                DateTime.UtcNow));
        modeExecutor.Setup(item => item.EvaluateAsync(It.IsAny<SystemProtectionExecutionContext>(), It.IsAny<CancellationToken>()))
            .Callback<SystemProtectionExecutionContext, CancellationToken>((context, _) => capturedContext = context)
            .ReturnsAsync(SystemProtectionExecutionDecision.Allow());

        SystemProtectionBehavior<LoginUserCommand, string> behavior = new(logger.Object, stateStore.Object, modeExecutor.Object);

        string result = await behavior.Handle(new LoginUserCommand(), () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
        capturedContext.Should().NotBeNull();
        capturedContext!.OperationKind.Should().Be(SystemProtectionOperationKind.Authentication);
    }
}
