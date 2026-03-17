using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

/// <summary>
/// 登录保护信号联动测试。
/// </summary>
[TestFixture]
public class LoginProtectionSignalTests
{
    /// <summary>
    /// 测试异常登录需要验证码时会上报保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_AnomalousLoginChallengeRequired()
    {
        await using AppDbContext context = CreateContext("login-protection-signal-anomalous");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-old");
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "signal", 1, 2));
        LoginUserCommandHandler handler = CreateHandler(context, signalSink.Object, new AuthSecurityOptions
        {
            RequireCaptchaAfterFailures = 10,
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            SessionLifetimeHours = 24
        });

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            ClientIp = "10.1.0.2",
            UserAgent = "ua-new"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ANOMALOUS_LOGIN_CHALLENGE_REQUIRED");
        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "login" && signal.Name == "anomalous_login"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// 测试登录锁定时会上报保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_LoginLockoutTriggered()
    {
        await using AppDbContext context = CreateContext("login-protection-signal-lockout");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.FailedLoginCount = 4;
        await context.SaveChangesAsync();
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.ReadOnlyDegraded, "signal", 1, 1));
        LoginUserCommandHandler handler = CreateHandler(context, signalSink.Object, new AuthSecurityOptions
        {
            RequireCaptchaAfterFailures = 10,
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            SessionLifetimeHours = 24
        });

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "wrong-password"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LOGIN_FAILED");
        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "login" && signal.Name == "login_lockout"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// 创建登录处理器。
    /// </summary>
    /// <param name="context">数据库上下文。</param>
    /// <param name="signalSink">系统保护信号接收接口。</param>
    /// <returns>登录处理器。</returns>
    private static LoginUserCommandHandler CreateHandler(AppDbContext context, ISystemProtectionSignalSink signalSink, AuthSecurityOptions? customOptions = null)
    {
        Mock<IUserPermissionSessionVersionStore> sessionStore = new();
        sessionStore.Setup(item => item.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var unitOfWork = new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context);
        AuthSecurityOptions options = customOptions ?? new AuthSecurityOptions
        {
            RequireCaptchaAfterFailures = 3,
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            SessionLifetimeHours = 24
        };
        return new LoginUserCommandHandler(context, unitOfWork, sessionStore.Object, Options.Create(options), null, signalSink);
    }

    /// <summary>
    /// 创建内存数据库上下文。
    /// </summary>
    /// <param name="name">数据库名称。</param>
    /// <returns>数据库上下文。</returns>
    private static AppDbContext CreateContext(string name)
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        AppDbContext context = new(options);
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>
    /// 写入测试用户。
    /// </summary>
    /// <param name="context">数据库上下文。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="password">密码。</param>
    /// <returns>表示异步操作的任务。</returns>
    private static async Task SeedUserAsync(AppDbContext context, string userId, string password)
    {
        string salt = HashHelper.GenerateSalt();
        string hash = HashHelper.HashPassword(password, salt);
        context.UserAccounts.Add(new UserAccount
        {
            UserId = userId,
            DisplayName = "tester",
            Email = $"{userId}@example.com",
            Roles = "admin",
            Status = UserStatus.Active,
            PasswordSalt = salt,
            PasswordHash = hash,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// 写入测试会话。
    /// </summary>
    /// <param name="context">数据库上下文。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="clientIp">客户端 IP。</param>
    /// <param name="userAgent">用户代理。</param>
    /// <returns>表示异步操作的任务。</returns>
    private static async Task SeedSessionAsync(AppDbContext context, string userId, string clientIp, string userAgent)
    {
        context.UserSessions.Add(new UserSession
        {
            UserId = userId,
            TokenHash = HashHelper.Sha256(Guid.NewGuid().ToString("N")),
            TokenSalt = string.Empty,
            SessionVersion = "ver-seed",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            ClientIp = clientIp,
            UserAgent = userAgent,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
    }
}
