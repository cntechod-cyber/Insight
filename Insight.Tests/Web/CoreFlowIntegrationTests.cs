using FluentAssertions;
using Insight.Application.Core.DependencyInjection;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Core.Repositories;
using Insight.Infrastructure.Modules.SystemManagement.Services.Transaction;
using Insight.Models.Entities;
using Insight.Shared.Cryptography;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Repositories.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.UnitOfWork.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using System.Security.Cryptography;

namespace Insight.Tests.Web;

[TestFixture]
public class CoreFlowIntegrationTests
{
    [Test]
    public async Task Should_ExecuteControllerToBusToHandlerFlow_When_RecoverCommandSent()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddSingleton<IRequestContextAccessor>(new CoreFlowRequestContextAccessor("user-1", new[] { "admin" }, "trace-flow", true));
        services.AddApplicationServices(typeof(ICommandBus).Assembly, typeof(AppDbContext).Assembly);
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<DbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork, global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork>();
        services.AddScoped(typeof(IRepository<,>), typeof(Repository<,>));
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<IAdminKeyService, AdminKeyService>();
        services.AddSingleton<IFailureCounter, InMemoryFailureCounter>();
        services.AddSingleton<IDistributedLock, InMemoryDistributedLock>();
        Mock<IServerHardwareDetector> detector = new();
        var snapshot = new ServerHardwareSnapshot { Fingerprint = "flow-hw-001" };
        detector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(snapshot);
        detector.Setup(x => x.VerifyHardwareIntegrity(snapshot)).Returns(new ServerHardwareIntegrityResult
        {
            Status = HardwareStatusEnum.Intact,
            RiskLevel = HardwareRiskLevel.Safe
        });
        services.AddSingleton<IServerHardwareDetector>(detector.Object);
        services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        await using var provider = services.BuildServiceProvider();
        await using (AsyncServiceScope initScope = provider.CreateAsyncScope())
        {
            AppDbContext initContext = initScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await initContext.Database.EnsureCreatedAsync();
            await SeedAdminKeyAsync(initContext, "admin-flow-key");
            await SeedRecoveryTokenAsync(initContext, "flow-token-001");
        }

        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        var commandBus = scope.ServiceProvider.GetRequiredService<ICommandBus>();
        var command = new RecoverSystemCommand
        {
            AdminKey = "admin-flow-key",
            RecoveryToken = "flow-token-001",
            IdempotencyKey = "flow-1"
        };

        object result = await commandBus.SendAsync<RecoverSystemCommand, SystemRecoverResult>(command, CancellationToken.None);
        var typedResult = result.Should().BeAssignableTo<IResult<SystemRecoverResult>>().Subject;
        typedResult.IsSuccess.Should().BeTrue();
        object duplicateResult = await commandBus.SendAsync<RecoverSystemCommand, SystemRecoverResult>(command, CancellationToken.None);
        var typedDuplicateResult = duplicateResult.Should().BeAssignableTo<IResult<SystemRecoverResult>>().Subject;
        typedDuplicateResult.IsSuccess.Should().BeTrue();

        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.HardwareProfiles.Should().ContainSingle(x => x.Fingerprint == "flow-hw-001");
        dbContext.AuditLogOutboxes.Count(x => x.EventType == "RecoverSystemCommand.Succeeded").Should().Be(1);
    }

    private static async Task SeedAdminKeyAsync(AppDbContext context, string plainText)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            plainText,
            saltBytes,
            310000,
            HashAlgorithmName.SHA256,
            32);

        await context.AdminKeys.AddAsync(new AdminKey
        {
            KeyHash = Convert.ToBase64String(hashBytes),
            Salt = Convert.ToBase64String(saltBytes),
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "integration-test"
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedRecoveryTokenAsync(AppDbContext context, string token)
    {
        await context.RecoveryTokens.AddAsync(new RecoveryToken
        {
            TokenHash = HashHelper.Sha256(token),
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "integration-test"
        });
        await context.SaveChangesAsync();
    }
}


