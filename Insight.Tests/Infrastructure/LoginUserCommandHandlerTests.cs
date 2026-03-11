using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Handlers;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class LoginUserCommandHandlerTests
{
    [Test]
    public async Task Should_ReturnChallengeRequired_When_ClientIpChangedWithoutCaptcha()
    {
        await using var context = CreateContext("login-anomalous-ip-require-captcha");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-old");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            ClientIp = "10.1.0.2",
            UserAgent = "ua-new"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("ANOMALOUS_LOGIN_CHALLENGE_REQUIRED");
    }

    [Test]
    public async Task Should_LoginSuccessfully_When_ClientIpChangedAndCaptchaValid()
    {
        await using var context = CreateContext("login-anomalous-ip-with-captcha");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-old");
        await SeedChallengeAsync(context, "tester", "captcha-token", "123456");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            ClientIp = "10.1.0.2",
            UserAgent = "ua-new",
            CaptchaToken = "captcha-token",
            CaptchaCode = "123456"
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("tester");
        context.UserSessions.Count(item => item.UserId == "tester").Should().Be(2);
        LoginChallenge? challenge = await context.LoginChallenges.SingleAsync(item => item.UserId == "tester");
        challenge.ConsumedAtUtc.Should().NotBeNull();
    }

    [Test]
    public async Task Should_LoginSuccessfully_When_ClientIpUnchangedWithoutCaptcha()
    {
        await using var context = CreateContext("login-normal-ip-without-captcha");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            ClientIp = "10.0.0.1"
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("tester");
    }

    [Test]
    public async Task Should_LoginSuccessfully_When_GeoChangedButDeviceFingerprintUnchanged()
    {
        await using var context = CreateContext("login-geo-changed-device-unchanged");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-same");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            ClientIp = "10.1.0.2",
            UserAgent = "ua-same"
        }, CancellationToken.None);
        await context.SaveChangesAsync();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("tester");
    }

    private static LoginUserCommandHandler CreateHandler(AppDbContext context)
    {
        var sessionStore = new Mock<IUserPermissionSessionVersionStore>();
        sessionStore.Setup(item => item.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("ver-001");
        var unitOfWork = new global::Insight.Infrastructure.Services.UnitOfWork.UnitOfWork(context);
        AuthSecurityOptions options = new()
        {
            RequireCaptchaAfterFailures = 3,
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            SessionLifetimeHours = 24
        };
        return new LoginUserCommandHandler(context, unitOfWork, sessionStore.Object, Options.Create(options));
    }

    private static AppDbContext CreateContext(string name)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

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

    private static async Task SeedSessionAsync(AppDbContext context, string userId, string clientIp, string? userAgent = null)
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

    private static async Task SeedChallengeAsync(AppDbContext context, string userId, string token, string code)
    {
        context.LoginChallenges.Add(new LoginChallenge
        {
            UserId = userId,
            TokenHash = HashHelper.Sha256(token),
            CodeHash = HashHelper.Sha256(code),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
    }
}
