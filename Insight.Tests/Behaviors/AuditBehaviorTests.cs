// @file audit-behavior-tests.cs
// @description 审计行为单元测试。

using FluentAssertions;
using Insight.Application.Modules.RoleManagement.Commands;
using Insight.Application.Modules.RoleManagement.Models;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Text.Json;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 审计行为测试。
/// </summary>
[TestFixture]
public class AuditBehaviorTests
{
    /// <summary>
    /// 测试审计行为会调用下一个处理器。
    /// </summary>
    [Test]
    public async Task Should_InvokeNext_When_HandleCalled()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object, outboxWriter.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
        outboxWriter.Verify(x => x.WriteAsync(
            It.Is<string>(e => e.Contains("Succeeded")),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_WriteFailedOutboxAndRethrow_When_HandlerThrows()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object, outboxWriter.Object);
        RequestHandlerDelegate<string> next = () => throw new InvalidOperationException("boom");

        var action = async () => await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        outboxWriter.Verify(x => x.WriteAsync(
            It.Is<string>(e => e.Contains("Failed")),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Should_RethrowOriginalException_When_FailureOutboxWriteThrows()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        outboxWriter
            .Setup(x => x.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("outbox failed"));
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object, outboxWriter.Object);
        RequestHandlerDelegate<string> next = () => throw new ArgumentException("handler failed");

        var action = async () => await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        var exception = await action.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Contain("handler failed");
    }

    [Test]
    public async Task Should_StillInvokeNext_When_OutboxWriterIsNull()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object);
        var called = false;
        RequestHandlerDelegate<string> next = () =>
        {
            called = true;
            return Task.FromResult("ok");
        };

        var result = await behavior.Handle(new TestRequest(), next, CancellationToken.None);

        called.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Test]
    public async Task Should_IncludeContextValuesInPayload_When_ContextAccessorProvided()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        var contextAccessor = new Mock<IRequestContextAccessor>();
        contextAccessor.SetupGet(x => x.UserId).Returns("u-1");
        contextAccessor.SetupGet(x => x.TraceId).Returns("t-1");
        contextAccessor.SetupGet(x => x.Roles).Returns(Array.Empty<string>());
        string? payload = null;
        outboxWriter
            .Setup(x => x.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, p, _) => payload = p)
            .Returns(Task.CompletedTask);
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object, outboxWriter.Object, contextAccessor.Object);

        await behavior.Handle(new TestRequest(), () => Task.FromResult("ok"), CancellationToken.None);

        payload.Should().Contain("u-1");
        payload.Should().Contain("t-1");
    }

    [Test]
    public async Task Should_MaskSensitiveFields_When_WritingOutboxPayload()
    {
        var logger = new Mock<ILogger<AuditBehavior<SensitiveTestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        string? payload = null;
        outboxWriter
            .Setup(x => x.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, p, _) => payload = p)
            .Returns(Task.CompletedTask);
        var behavior = new AuditBehavior<SensitiveTestRequest, string>(logger.Object, outboxWriter.Object);
        var request = new SensitiveTestRequest
        {
            AdminKey = "admin-secret",
            HardwareFingerprint = "hw-001",
            Payload = new SensitiveNestedPayload
            {
                RecoveryToken = "token-001"
            }
        };

        await behavior.Handle(request, () => Task.FromResult("ok"), CancellationToken.None);

        payload.Should().NotBeNull();
        using JsonDocument doc = JsonDocument.Parse(payload!);
        JsonElement requestElement = doc.RootElement.GetProperty("Request");
        requestElement.GetProperty("AdminKey").GetString().Should().Be("******");
        requestElement.GetProperty("HardwareFingerprint").GetString().Should().Be("******");
        requestElement.GetProperty("Payload").GetProperty("RecoveryToken").GetString().Should().Be("******");
    }

    [Test]
    public async Task Should_IncludeResponseSnapshot_When_HandlerSucceeded()
    {
        var logger = new Mock<ILogger<AuditBehavior<TestRequest, string>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        string? payload = null;
        outboxWriter
            .Setup(x => x.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, p, _) => payload = p)
            .Returns(Task.CompletedTask);
        var behavior = new AuditBehavior<TestRequest, string>(logger.Object, outboxWriter.Object);

        await behavior.Handle(new TestRequest(), () => Task.FromResult("ok"), CancellationToken.None);

        payload.Should().NotBeNull();
        using JsonDocument doc = JsonDocument.Parse(payload!);
        doc.RootElement.GetProperty("ResponseType").GetString().Should().Contain("String");
        doc.RootElement.GetProperty("Response").GetString().Should().Be("ok");
    }

    [Test]
    public async Task Should_RecordCopyRoleRequestAndResponse_When_CopyRoleSucceeded()
    {
        var logger = new Mock<ILogger<AuditBehavior<CopyRoleCommand, RoleSummary>>>();
        var outboxWriter = new Mock<IAuditOutboxWriter>();
        string? payload = null;
        outboxWriter
            .Setup(x => x.WriteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, p, _) => payload = p)
            .Returns(Task.CompletedTask);
        var behavior = new AuditBehavior<CopyRoleCommand, RoleSummary>(logger.Object, outboxWriter.Object);
        CopyRoleCommand request = new()
        {
            SourceRoleName = "admin",
            NewRoleName = "admin-copy",
            Description = "复制角色"
        };

        await behavior.Handle(
            request,
            () => Task.FromResult(new RoleSummary("admin-copy", "Active", "Department", "复制角色", DateTime.UtcNow)),
            CancellationToken.None);

        payload.Should().NotBeNull();
        using JsonDocument doc = JsonDocument.Parse(payload!);
        JsonElement requestElement = doc.RootElement.GetProperty("Request");
        requestElement.GetProperty("SourceRoleName").GetString().Should().Be("admin");
        requestElement.GetProperty("NewRoleName").GetString().Should().Be("admin-copy");
        JsonElement responseElement = doc.RootElement.GetProperty("Response");
        responseElement.GetProperty("RoleName").GetString().Should().Be("admin-copy");
        responseElement.GetProperty("DataScope").GetString().Should().Be("Department");
    }
}


