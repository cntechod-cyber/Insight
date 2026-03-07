using FluentAssertions;
using Insight.Application.Behaviors;
using Insight.Application.Commands;
using Insight.Application.Extensions;
using Insight.Application.Interfaces;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services;
using Insight.Infrastructure.Transaction;
using Insight.Shared.Cache.Implementations;
using Insight.Shared.Cache.Interfaces;
using Insight.Shared.Results.Interfaces;
using Insight.Shared.UnitOfWork;
using Insight.Web.Controllers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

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
        services.AddSingleton<IRequestContextAccessor>(new CoreFlowRequestContextAccessor("user-1", new[] { "admin" }, "trace-flow"));
        services.AddApplicationServices(typeof(SystemController).Assembly, typeof(ServiceCollectionExtensions).Assembly);
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<IAuditOutboxWriter, EfAuditOutboxWriter>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthenticationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RateLimitBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(HardwareGuardBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(DataValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        await using var provider = services.BuildServiceProvider();
        await using (AsyncServiceScope initScope = provider.CreateAsyncScope())
        {
            AppDbContext initContext = initScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await initContext.Database.EnsureCreatedAsync();
        }

        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        var commandBus = scope.ServiceProvider.GetRequiredService<ICommandBus>();
        var command = new RecoverSystemCommand
        {
            RecoveryToken = "INSIGHT-RECOVER-KEY",
            IdempotencyKey = "flow-1",
            HardwareFingerprint = "flow-hw-001"
        };

        object result = await commandBus.SendAsync<RecoverSystemCommand, SystemRecoverResult>(command, CancellationToken.None);
        var typedResult = result.Should().BeAssignableTo<IResult<SystemRecoverResult>>().Subject;
        typedResult.IsSuccess.Should().BeTrue();

        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.HardwareProfiles.Should().ContainSingle(x => x.Fingerprint == "flow-hw-001");
        dbContext.AuditLogOutboxes.Should().Contain(x => x.EventType == "RecoverSystemCommand.Succeeded");
    }

}
