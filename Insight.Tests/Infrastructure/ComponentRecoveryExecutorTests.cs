using FluentAssertions;
using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Resilience.Services;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 组件恢复执行器测试。
/// </summary>
[TestFixture]
public class ComponentRecoveryExecutorTests
{
    /// <summary>
    /// 测试已注册组件会执行恢复和验证逻辑。
    /// </summary>
    [Test]
    public async Task Should_RunRecoveryAndVerification_When_ComponentRegistered()
    {
        InMemoryComponentRecoveryRegistry registry = new();
        registry.Register(new ComponentRecoveryRegistration(
            "RabbitMqPublishExecutor",
            ComponentRecoveryKind.RebuildConnection,
            "Platform",
            _ => Task.FromResult("connection rebuilt"),
            _ => Task.FromResult(true)));
        ComponentRecoveryExecutor executor = new(registry);

        ComponentRecoveryResult? result = await executor.TryRecoverAsync("RabbitMqPublishExecutor", CancellationToken.None);

        result.Should().NotBeNull();
        result!.Succeeded.Should().BeTrue();
        result.Verified.Should().BeTrue();
        result.RecoveryKind.Should().Be(ComponentRecoveryKind.RebuildConnection);
        result.Detail.Should().Be("connection rebuilt");
    }

    /// <summary>
    /// 测试未注册组件返回空结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnNull_When_ComponentNotRegistered()
    {
        InMemoryComponentRecoveryRegistry registry = new();
        ComponentRecoveryExecutor executor = new(registry);

        ComponentRecoveryResult? result = await executor.TryRecoverAsync("missing-component", CancellationToken.None);

        result.Should().BeNull();
    }
}
