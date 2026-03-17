using FluentAssertions;
using Insight.Application.Core.Behaviors;
using Insight.Application.Core.Enums;
using Insight.Infrastructure.Core.Resilience.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 模块保护行为测试。
/// </summary>
[TestFixture]
public class ModuleProtectionBehaviorTests
{
    /// <summary>
    /// 测试模块处于只读降级模式时会阻断写请求。
    /// </summary>
    [Test]
    public async Task Should_BlockWriteRequest_When_ModuleIsReadOnlyDegraded()
    {
        Mock<ILogger<ModuleProtectionBehavior<TestModuleWriteCommand, string>>> logger = new();
        InMemoryModuleProtectionStateStore stateStore = new();
        stateStore.SetMode("Orders", ModuleProtectionMode.ReadOnlyDegraded, "runtime-health:Orders", DateTime.UtcNow, "test");
        ModuleProtectionBehavior<TestModuleWriteCommand, string> behavior = new(logger.Object, stateStore);

        Func<Task> action = async () => _ = await behavior.Handle(new TestModuleWriteCommand(), () => Task.FromResult("ok"), CancellationToken.None);

        global::Insight.Application.Core.Exceptions.ApplicationException exception =
            (await action.Should().ThrowAsync<global::Insight.Application.Core.Exceptions.ApplicationException>()).Which;
        exception.ErrorCode.Should().Be("MODULE_PROTECTION_BLOCKED");
    }

    /// <summary>
    /// 测试模块处于恢复模式时会放行控制请求。
    /// </summary>
    [Test]
    public async Task Should_AllowControlRequest_When_ModuleIsInRecoveryMode()
    {
        Mock<ILogger<ModuleProtectionBehavior<TestModuleControlCommand, string>>> logger = new();
        InMemoryModuleProtectionStateStore stateStore = new();
        stateStore.SetMode("Orders", ModuleProtectionMode.Recovery, "runtime-health:Orders", DateTime.UtcNow, "test");
        ModuleProtectionBehavior<TestModuleControlCommand, string> behavior = new(logger.Object, stateStore);

        string result = await behavior.Handle(new TestModuleControlCommand(), () => Task.FromResult("ok"), CancellationToken.None);

        result.Should().Be("ok");
    }
}
