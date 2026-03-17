using FluentAssertions;
using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Models;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Core.Resilience.Services;
using Insight.Models.Entities;
using Insight.Models.Enums;
using Insight.Shared.Cryptography;
using Insight.Application.Modules.SystemManagement.Interfaces;
using Insight.Application.Modules.SystemManagement.Models;
using Insight.Web.Core.Observability;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Web;

/// <summary>
/// 系统完整性检测后台服务测试。
/// </summary>
[TestFixture]
public class SystemIntegrityWorkerTests
{
    /// <summary>
    /// 测试关键配置发生变化时会触发系统完整性保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_ProtectedConfigurationChanged()
    {
        string databaseName = "integrity-db-" + Guid.NewGuid().ToString("N");
        await using AppDbContext dbContext = await CreateDbContextAsync(databaseName);
        Dictionary<string, string?> configurationValues = new()
        {
            ["Authentication:ApiKey"] = "alpha-key",
            ["StartupSecurity:MinimumApiKeyLength"] = "16",
            ["SystemProtectionAutomation:Enabled"] = "false"
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();
        string contentRootPath = CreateTempDirectory();
        File.WriteAllText(Path.Combine(contentRootPath, "appsettings.json"), "{ \"demo\": true }");
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.EmergencyLocked, "integrity", 1, 1));
        SystemIntegrityWorker worker = CreateWorker(databaseName, configuration, contentRootPath, signalSink.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);
        configuration["Authentication:ApiKey"] = "beta-key";
        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "system-integrity" && signal.Name == "protected_configuration_changed"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        Directory.Delete(contentRootPath, true);
    }

    /// <summary>
    /// 测试安全审计链损坏时会触发系统完整性保护信号。
    /// </summary>
    [Test]
    public async Task Should_ReportProtectionSignal_When_AuditChainInvalid()
    {
        string databaseName = "integrity-db-" + Guid.NewGuid().ToString("N");
        await using AppDbContext dbContext = await CreateDbContextAsync(databaseName);
        dbContext.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 1,
            EventType = "role.updated",
            Payload = "{\"id\":1}",
            LoggedAtUtc = DateTime.UtcNow,
            PayloadHash = "tampered",
            PreviousChainHash = string.Empty,
            ChainHash = "broken",
            Signature = "broken",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        string contentRootPath = CreateTempDirectory();
        File.WriteAllText(Path.Combine(contentRootPath, "appsettings.json"), "{ \"demo\": true }");
        Mock<ISystemProtectionSignalSink> signalSink = new();
        signalSink
            .Setup(item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemProtectionCoordinationDecision(false, false, SystemProtectionMode.EmergencyLocked, "integrity", 1, 1));
        SystemIntegrityWorker worker = CreateWorker(databaseName, configuration, contentRootPath, signalSink.Object);

        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(
                It.Is<SystemProtectionSignal>(signal => signal.Source == "system-integrity" && signal.Name == "security_audit_chain_invalid"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        Directory.Delete(contentRootPath, true);
    }

    /// <summary>
    /// 测试维护窗口允许的配置变更会被抑制但仍被记录。
    /// </summary>
    [Test]
    public async Task Should_SuppressProtectionSignal_When_TargetWithinMaintenanceWindow()
    {
        string databaseName = "integrity-db-" + Guid.NewGuid().ToString("N");
        await using AppDbContext dbContext = await CreateDbContextAsync(databaseName);
        Dictionary<string, string?> configurationValues = new()
        {
            ["Authentication:ApiKey"] = "alpha-key"
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();
        string contentRootPath = CreateTempDirectory();
        File.WriteAllText(Path.Combine(contentRootPath, "appsettings.json"), "{ \"demo\": true }");
        Mock<ISystemProtectionSignalSink> signalSink = new();
        InMemorySystemSecurityDetectionStore detectionStore = new();
        SystemIntegrityWorker worker = CreateWorker(
            databaseName,
            configuration,
            contentRootPath,
            signalSink.Object,
            detectionStore,
            new SystemIntegrityOptions
            {
                Enabled = true,
                ProtectedConfigurationSections = ["Authentication"],
                ProtectedFilePaths = ["appsettings.json"],
                ProtectedTables = ["SystemProtectionStates"],
                MaintenanceWindows =
                [
                    new IntegrityMaintenanceWindowOptions
                    {
                        StartUtc = DateTime.UtcNow.AddMinutes(-5),
                        EndUtc = DateTime.UtcNow.AddMinutes(5),
                        Reason = "release window",
                        AllowedTargets = ["Authentication"]
                    }
                ]
            });

        await worker.ExecuteOnceAsync(CancellationToken.None);
        configuration["Authentication:ApiKey"] = "beta-key";
        await worker.ExecuteOnceAsync(CancellationToken.None);

        signalSink.Verify(
            item => item.ReportAsync(It.IsAny<SystemProtectionSignal>(), It.IsAny<CancellationToken>()),
            Times.Never);
        detectionStore.GetRecent(new SystemSecurityDetectionQueryCriteria(1, 10, null, null, null), out _)
            .Should().Contain(item => item.Suppressed && item.Target == "Authentication");
        Directory.Delete(contentRootPath, true);
    }

    /// <summary>
    /// 创建系统完整性检测后台服务。
    /// </summary>
    /// <param name="databaseName">数据库名称。</param>
    /// <param name="configuration">配置对象。</param>
    /// <param name="contentRootPath">内容根目录。</param>
    /// <param name="signalSink">系统保护信号接收接口。</param>
    /// <returns>系统完整性检测后台服务。</returns>
    private static SystemIntegrityWorker CreateWorker(string databaseName, IConfiguration configuration, string contentRootPath, ISystemProtectionSignalSink signalSink, InMemorySystemSecurityDetectionStore? detectionStore = null, SystemIntegrityOptions? customOptions = null)
    {
        ServiceCollection services = new();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        IServiceProvider provider = services.BuildServiceProvider();
        Mock<IHostEnvironment> hostEnvironment = new();
        hostEnvironment.SetupGet(item => item.ContentRootPath).Returns(contentRootPath);
        hostEnvironment.SetupGet(item => item.EnvironmentName).Returns("Development");
        hostEnvironment.SetupGet(item => item.ApplicationName).Returns("Insight.Web");
        hostEnvironment.SetupGet(item => item.ContentRootFileProvider).Returns(new PhysicalFileProvider(contentRootPath));
        SystemIntegrityOptions optionsValue = customOptions ?? new SystemIntegrityOptions
        {
            Enabled = true,
            ProtectedConfigurationSections = ["Authentication", "StartupSecurity", "SystemProtectionAutomation"],
            ProtectedFilePaths = ["appsettings.json"],
            ProtectedTables = ["SystemProtectionStates"]
        };
        Mock<ILogger<SystemIntegrityWorker>> logger = new();
        Mock<ISystemIntegrityPolicyStore> policyStore = new();
        policyStore.Setup(item => item.GetCurrent()).Returns(new SystemIntegrityPolicySnapshot(
            optionsValue.AllowedConfigurationChanges,
            optionsValue.AllowedFileChanges,
            optionsValue.AllowedTableChanges,
            optionsValue.MaintenanceWindows.Select(item => new SystemIntegrityMaintenanceWindow(item.StartUtc, item.EndUtc, item.Reason, item.AllowedTargets)).ToArray(),
            DateTime.UtcNow,
            "test"));
        return new SystemIntegrityWorker(Options.Create(optionsValue), configuration, provider.GetRequiredService<IServiceScopeFactory>(), logger.Object, hostEnvironment.Object, detectionStore ?? new InMemorySystemSecurityDetectionStore(), policyStore.Object, null, signalSink);
    }

    /// <summary>
    /// 创建内存数据库上下文。
    /// </summary>
    /// <returns>应用数据库上下文。</returns>
    /// <param name="databaseName">数据库名称。</param>
    /// <returns>应用数据库上下文。</returns>
    private static async Task<AppDbContext> CreateDbContextAsync(string databaseName)
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        AppDbContext context = new(options);
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    /// <summary>
    /// 创建临时目录。
    /// </summary>
    /// <returns>临时目录路径。</returns>
    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "insight-integrity-" + HashHelper.Sha256(Guid.NewGuid().ToString("N"))[..8]);
        Directory.CreateDirectory(path);
        return path;
    }
}
