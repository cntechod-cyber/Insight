using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.Auth.Commands;
using Insight.Application.Modules.Auth.Options;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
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
        var handler = CreateHandler(context, new AuthSecurityOptions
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
    }

    [Test]
    public async Task Should_LoginSuccessfully_When_ClientIpChangedAndCaptchaValid()
    {
        await using var context = CreateContext("login-anomalous-ip-with-captcha");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-old");
        await SeedChallengeAsync(context, "tester", "captcha-token", "123456");
        var handler = CreateHandler(context, new AuthSecurityOptions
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

    [Test]
    public async Task Should_ReturnRequired_When_UserIdOrPasswordMissing()
    {
        await using var context = CreateContext("login-required");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = " "
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LOGIN_REQUIRED");
    }

    [Test]
    public async Task Should_ReturnLoginFailed_When_UserNotFound()
    {
        await using var context = CreateContext("login-user-not-found");
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "unknown",
            Password = "P@ssw0rd"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LOGIN_FAILED");
    }

    [Test]
    public async Task Should_ReturnDisabled_When_UserStatusNotActive()
    {
        await using var context = CreateContext("login-disabled");
        await SeedUserAsync(context, "tester", "P@ssw0rd", UserStatus.Disabled);
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_DISABLED");
    }

    [Test]
    public async Task Should_ReturnLocked_When_UserStillLocked()
    {
        await using var context = CreateContext("login-locked");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.LockedUntilUtc = DateTime.UtcNow.AddMinutes(5);
        await context.SaveChangesAsync();
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("USER_LOCKED");
    }

    [Test]
    public async Task Should_ReturnPasswordNotSet_When_PasswordDataMissing()
    {
        await using var context = CreateContext("login-password-not-set");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.PasswordHash = null;
        account.PasswordSalt = null;
        await context.SaveChangesAsync();
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("PASSWORD_NOT_SET");
    }

    [Test]
    public async Task Should_ReturnCaptchaInvalid_When_FailureCountReachedAndCaptchaWrong()
    {
        await using var context = CreateContext("login-captcha-invalid");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.FailedLoginCount = 3;
        await context.SaveChangesAsync();
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            CaptchaToken = "token",
            CaptchaCode = "wrong"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("CAPTCHA_INVALID");
    }

    [Test]
    public async Task Should_ReturnCaptchaInvalid_When_ChallengeExpired()
    {
        await using var context = CreateContext("login-captcha-expired");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.FailedLoginCount = 3;
        await context.SaveChangesAsync();
        context.LoginChallenges.Add(new LoginChallenge
        {
            UserId = "tester",
            TokenHash = HashHelper.Sha256("token-expired"),
            CodeHash = HashHelper.Sha256("123456"),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = CreateHandler(context);

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "P@ssw0rd",
            CaptchaToken = "token-expired",
            CaptchaCode = "123456"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("CAPTCHA_INVALID");
    }

    [Test]
    public async Task Should_LoginSuccessfully_When_IpChangedWithinSameGeoBucket()
    {
        await using var context = CreateContext("login-same-geo");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        await SeedSessionAsync(context, "tester", "10.0.0.1", "ua-old");
        var handler = CreateHandler(context, new AuthSecurityOptions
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
            ClientIp = "10.0.8.9",
            UserAgent = "ua-new"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.UserId.Should().Be("tester");
    }

    [Test]
    public async Task Should_IncreaseFailureAndLock_When_PasswordIncorrectAndThresholdReached()
    {
        await using var context = CreateContext("login-failed-lock");
        await SeedUserAsync(context, "tester", "P@ssw0rd");
        UserAccount account = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");
        account.FailedLoginCount = 4;
        await context.SaveChangesAsync();
        var handler = CreateHandler(context, new AuthSecurityOptions
        {
            RequireCaptchaAfterFailures = 10,
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            SessionLifetimeHours = 24
        });

        var result = await handler.HandleAsync(new LoginUserCommand
        {
            UserId = "tester",
            Password = "WrongP@ss"
        }, CancellationToken.None);
        await context.SaveChangesAsync();
        UserAccount updated = await context.UserAccounts.SingleAsync(item => item.UserId == "tester");

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("LOGIN_FAILED");
        updated.FailedLoginCount.Should().Be(5);
        updated.LockedUntilUtc.Should().NotBeNull();
        updated.LockedUntilUtc!.Value.Should().BeAfter(DateTime.UtcNow.AddMinutes(10));
    }

    private static LoginUserCommandHandler CreateHandler(AppDbContext context, AuthSecurityOptions? customOptions = null)
    {
        var sessionStore = new Mock<IUserPermissionSessionVersionStore>();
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

    private static async Task SeedUserAsync(AppDbContext context, string userId, string password, UserStatus status = UserStatus.Active)
    {
        string salt = HashHelper.GenerateSalt();
        string hash = HashHelper.HashPassword(password, salt);
        context.UserAccounts.Add(new UserAccount
        {
            UserId = userId,
            DisplayName = "tester",
            Email = $"{userId}@example.com",
            Roles = "admin",
            Status = status,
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


