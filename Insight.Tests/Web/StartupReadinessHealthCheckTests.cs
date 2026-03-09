using FluentAssertions;
using Insight.Application.Interfaces;
using Insight.Application.Models.Integrity;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Services.Security;
using Insight.Shared.Cache.Interfaces;
using Insight.Web.Services.HealthChecks;
using Insight.Web.Services.Options;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class StartupReadinessHealthCheckTests
{
    [Test]
    public async Task Should_ReturnHealthy_When_ConfigurationAndDependenciesAreReady()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-ready-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IRolePermissionSeedStatusStore statusStore = new RolePermissionSeedStatusStore();
        statusStore.Report("seeded", 2, "ok", 17);
        IServiceProvider serviceProvider = CreateServiceProvider(statusStore: statusStore);
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Data.Should().ContainKey("role_permission_seed_state");
        result.Data.Should().ContainKey("role_permission_seed_duration_ms");
        result.Data["role_permission_seed_state"].Should().Be("seeded");
        result.Data["role_permission_seed_duration_ms"].Should().Be(17L);
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_ConnectionStringMissing()
    {
        var configuration = CreateConfiguration(string.Empty, "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-missing-connection-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("connection string is missing");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_ApiKeyMissing()
    {
        var configuration = CreateConfiguration("DataSource=ready", string.Empty);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-missing-apikey-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions()), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("authentication api key is missing");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_DatabaseUnavailable()
    {
        var configuration = CreateConfiguration("Data Source=missing-ready-check.db;Mode=ReadOnly", "insight-dev-api-key");
        var sqliteConnection = new SqliteConnection("Data Source=missing-ready-check.db;Mode=ReadOnly");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(sqliteConnection)
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("database is not reachable");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_FileIntegrityCheckFailed()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-integrity-failed-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        var checker = new Mock<IFileIntegrityChecker>();
        checker
            .Setup(x => x.CheckAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(FileIntegrityCheckResult.Invalid(new[]
            {
                new FileIntegrityIssue("Program.cs", "sha256 mismatch")
            }));
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, checker.Object, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("file integrity baseline check failed");
        result.Description.Should().Contain("Program.cs");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_RequiredDependencyMissing()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-missing-dependency-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider(registerFeatureFlagService: false);
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("critical:dependency:service IFeatureFlagService is not registered");
    }

    [Test]
    public async Task Should_ReturnStandardizedFailureDescription_When_Unhealthy()
    {
        var configuration = CreateConfiguration(string.Empty, string.Empty);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-standardized-failure-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider(registerCacheService: false);
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions()), dbContext, null, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().StartWith("readiness check failed;");
        result.Description.Should().Contain("critical:config:connection string is missing");
        result.Description.Should().Contain("critical:secret:authentication api key is missing");
        result.Data.Should().ContainKey("failure_count");
        result.Data.Should().ContainKey("critical_count");
        result.Data.Should().ContainKey("categories");
        result.Data.Should().ContainKey("failures");
        result.Data.Should().ContainKey("role_permission_seed_state");
        result.Data.Should().ContainKey("role_permission_seed_reason");
        result.Data.Should().ContainKey("role_permission_seed_duration_ms");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_ApiVersionSupportedVersionsMissing()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-missing-version-supported-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        ApiVersioningOptions apiVersioningOptions = new()
        {
            HeaderName = "X-API-Version",
            QueryParameterName = "api-version",
            DefaultVersion = "1.0",
            SupportedVersions = new List<string>()
        };
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider, apiVersioningOptions);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("critical:config:supported api versions are missing");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_DefaultApiVersionNotSupported()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-default-version-invalid-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        ApiVersioningOptions apiVersioningOptions = new()
        {
            HeaderName = "X-API-Version",
            QueryParameterName = "api-version",
            DefaultVersion = "2.0",
            SupportedVersions = new List<string> { "1.0" }
        };
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider, apiVersioningOptions);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("critical:config:default api version is not in supported versions");
    }

    [Test]
    public async Task Should_ReturnHealthyWithoutData_When_ServiceProviderIsNull()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-service-provider-null-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Data.Should().BeEmpty();
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_ApiVersionHeaderAndQueryMissing()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-api-version-header-query-missing-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        ApiVersioningOptions apiVersioningOptions = new()
        {
            HeaderName = string.Empty,
            QueryParameterName = string.Empty,
            DefaultVersion = "1.0",
            SupportedVersions = new List<string> { "1.0" }
        };
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider, apiVersioningOptions);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("critical:config:api version header name is missing");
        result.Description.Should().Contain("critical:config:api version query parameter name is missing");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_When_DefaultApiVersionMissing()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-default-version-missing-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        ApiVersioningOptions apiVersioningOptions = new()
        {
            HeaderName = "X-API-Version",
            QueryParameterName = "api-version",
            DefaultVersion = " ",
            SupportedVersions = new List<string> { "1.0" }
        };
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider, apiVersioningOptions);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("critical:config:default api version is missing");
    }

    [Test]
    public async Task Should_ReturnUnhealthy_WithOnlyThreeIntegrityIssues_When_MoreThanThreeIssuesDetected()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-integrity-many-issues-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        var checker = new Mock<IFileIntegrityChecker>();
        checker
            .Setup(x => x.CheckAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(FileIntegrityCheckResult.Invalid(new[]
            {
                new FileIntegrityIssue("A.cs", "hash mismatch"),
                new FileIntegrityIssue("B.cs", "hash mismatch"),
                new FileIntegrityIssue("C.cs", "hash mismatch"),
                new FileIntegrityIssue("D.cs", "hash mismatch")
            }));
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, checker.Object, serviceProvider);

        var result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("A.cs");
        result.Description.Should().Contain("B.cs");
        result.Description.Should().Contain("C.cs");
        result.Description.Should().NotContain("D.cs");
    }

    [Test]
    public async Task Should_ReturnTrue_When_DatabaseIsInMemory()
    {
        var configuration = CreateConfiguration("DataSource=ready", "insight-dev-api-key");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("startup-canconnect-inmemory-db")
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);
        var method = typeof(StartupReadinessHealthCheck).GetMethod("CanConnectDatabaseAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        var task = (Task<bool>)method!.Invoke(check, new object[] { CancellationToken.None })!;

        (await task).Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnFalse_When_DatabaseCheckThrows()
    {
        var configuration = CreateConfiguration("Data Source=invalid-path.db;Mode=ReadOnly", "insight-dev-api-key");
        var connection = new SqliteConnection("Data Source=invalid-path.db;Mode=ReadOnly");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var dbContext = new AppDbContext(options);
        IServiceProvider serviceProvider = CreateServiceProvider();
        var check = new StartupReadinessHealthCheck(configuration, Options.Create(new HeaderAuthenticationOptions
        {
            ApiKey = "insight-dev-api-key"
        }), dbContext, null, serviceProvider);
        var method = typeof(StartupReadinessHealthCheck).GetMethod("CanConnectDatabaseAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        await dbContext.DisposeAsync();
        var task = (Task<bool>)method!.Invoke(check, new object[] { CancellationToken.None })!;

        (await task).Should().BeFalse();
    }

    private static IConfiguration CreateConfiguration(string connectionString, string apiKey)
    {
        Dictionary<string, string?> values = new()
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Authentication:ApiKey"] = apiKey
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static IServiceProvider CreateServiceProvider(bool registerCacheService = true, bool registerDistributedLockService = true, bool registerFeatureFlagService = true, IRolePermissionSeedStatusStore? statusStore = null)
    {
        ServiceCollection services = new();
        services.AddSingleton<IRolePermissionSeedStatusStore>(statusStore ?? new RolePermissionSeedStatusStore());
        if (registerCacheService)
        {
            services.AddSingleton(Mock.Of<ICacheService>());
        }

        if (registerDistributedLockService)
        {
            services.AddSingleton(Mock.Of<IDistributedLock>());
        }

        if (registerFeatureFlagService)
        {
            services.AddSingleton(Mock.Of<IFeatureFlagService>());
        }

        return services.BuildServiceProvider();
    }
}
